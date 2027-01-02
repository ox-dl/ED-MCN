using System;
using System.Collections.Generic;
using System.Linq;
using ED_MCN.Models;
using ED_MCN.Services.Cargo;
using ED_MCN.Services.Journal;
using ED_MCN.Services.Market;

namespace ED_MCN.Services.Colonies;

public sealed class ColonyRegistry : IColonyRegistry, IDisposable
{
    private readonly IJournalService _journal;
    private readonly IMarketService _market;
    private readonly ICargoService _cargo;
    private readonly object _gate = new();

    private readonly Dictionary<long, ColonyProject> _projects = new();

    private readonly Dictionary<long, (string? Station, string? System, string? SiteType)> _stations = new();

    /// <summary>Units bought since the last Market.json read, which only happens on reopen.</summary>
    private readonly Dictionary<(long MarketId, CommodityId Commodity), int> _stockSold = new();

    private bool _isDocked;
    private long? _dockedMarketId;
    private string? _currentStarSystem;
    private int? _holdCapacity;
    private JumpRange? _jumpRange;

    public ColonyRegistry(IJournalService journal, IMarketService market, ICargoService cargo)
    {
        _journal = journal;
        _market = market;
        _cargo = cargo;
    }

    public event EventHandler? Changed;

    public IReadOnlyList<ColonyProject> Projects
    {
        get
        {
            lock (_gate)
            {
                return _projects.Values
                    .OrderByDescending(p => p.IsActive)
                    .ThenBy(p => p.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();
            }
        }
    }

    public MarketSnapshot? CurrentMarket
    {
        get
        {
            var snapshot = _market.Current;
            if (snapshot is null) return null;

            lock (_gate)
            {
                // Market.json keeps its contents after undocking: only trust it while docked here.
                return _isDocked && _dockedMarketId == snapshot.MarketId ? snapshot : null;
            }
        }
    }

    public DockedStation? CurrentStation
    {
        get
        {
            lock (_gate)
            {
                if (!_isDocked || _dockedMarketId is not { } marketId) return null;

                _stations.TryGetValue(marketId, out var identity);
                _projects.TryGetValue(marketId, out var site);
                return new DockedStation(
                    site?.DisplayName ?? identity.Station, identity.System ?? _currentStarSystem, site);
            }
        }
    }

    public string? CurrentStarSystem
    {
        get
        {
            lock (_gate) return _currentStarSystem;
        }
    }

    public int HoldUnits => _cargo.Hold.Values.Sum();

    public int? HoldCapacity
    {
        get
        {
            lock (_gate) return _holdCapacity;
        }
    }

    public JumpRange? JumpRange
    {
        get
        {
            lock (_gate) return _jumpRange;
        }
    }

    public void Start()
    {
        _journal.ProjectUpdated += OnProjectUpdated;
        _journal.StationIdentified += OnStationIdentified;
        _journal.CommodityPurchased += OnCommodityPurchased;
        _journal.LocationChanged += OnLocationChanged;
        _journal.ShipChanged += OnShipChanged;
        _market.MarketUpdated += OnMarketUpdated;
        _cargo.CargoChanged += OnCargoChanged;

        _market.Start();
        _cargo.Start();

        // Last: the journal replay raises events the others must already be wired for.
        _journal.Start();
    }

    public void Stop()
    {
        _journal.ProjectUpdated -= OnProjectUpdated;
        _journal.StationIdentified -= OnStationIdentified;
        _journal.CommodityPurchased -= OnCommodityPurchased;
        _journal.LocationChanged -= OnLocationChanged;
        _journal.ShipChanged -= OnShipChanged;
        _market.MarketUpdated -= OnMarketUpdated;
        _cargo.CargoChanged -= OnCargoChanged;

        _journal.Stop();
        _market.Stop();
        _cargo.Stop();
    }

    public void Dispose() => Stop();

    public IReadOnlyList<CommodityDemand> GetStationDemands(long? projectMarketId = null)
    {
        var market = CurrentMarket;
        if (market is null) return Array.Empty<CommodityDemand>();

        return BuildDemands(market, projectMarketId)
            .Where(demand => demand.UnitsToBuy > 0)
            .OrderByDescending(demand => demand.Outstanding)
            .ThenBy(demand => demand.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public IReadOnlyList<CommodityDemand> GetAllDemands(long? projectMarketId = null)
    {
        return BuildDemands(CurrentMarket, projectMarketId)
            .Where(demand => demand.Outstanding > 0)
            .OrderByDescending(demand => demand.Outstanding)
            .ThenBy(demand => demand.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private List<CommodityDemand> BuildDemands(MarketSnapshot? market, long? projectMarketId = null)
    {
        List<ColonyProject> projects;
        Dictionary<(long, CommodityId), int> sold;
        lock (_gate)
        {
            projects = _projects.Values
                .Where(p => p.IsActive && (projectMarketId is null || p.MarketId == projectMarketId))
                .ToList();
            sold = new Dictionary<(long, CommodityId), int>(_stockSold);
        }

        var hold = _cargo.Hold;
        var shares = new Dictionary<CommodityId, List<ColonyShare>>();
        var labels = new Dictionary<CommodityId, string>();

        foreach (var project in projects)
        {
            foreach (var requirement in project.ResourcesRequired)
            {
                if (requirement.IsSatisfied) continue;

                if (!shares.TryGetValue(requirement.Commodity, out var list))
                {
                    list = new List<ColonyShare>();
                    shares[requirement.Commodity] = list;
                    labels[requirement.Commodity] = requirement.DisplayName;
                }

                list.Add(new ColonyShare(project, requirement.RemainingAmount));
            }
        }

        var demands = new List<CommodityDemand>(shares.Count);
        foreach (var (commodity, colonies) in shares)
        {
            MarketCommodity? offer = null;
            var offerFound = market is not null && market.Items.TryGetValue(commodity, out offer);

            var stock = offerFound ? offer!.Stock : 0;
            if (offerFound && market is not null
                && sold.TryGetValue((market.MarketId, commodity), out var bought))
            {
                stock = Math.Max(0, stock - bought);
            }

            hold.TryGetValue(commodity, out var inHold);

            demands.Add(new CommodityDemand
            {
                Commodity = commodity,
                DisplayName = offerFound ? offer!.DisplayName : labels[commodity],
                BuyPrice = offerFound ? offer!.BuyPrice : 0,
                StationStock = stock,
                InHold = inHold,
                IsSoldHere = offerFound && stock > 0,
                Colonies = colonies.OrderByDescending(share => share.RemainingAmount).ToList(),
            });
        }

        return demands;
    }

    private void OnProjectUpdated(object? sender, ColonyProjectUpdatedEventArgs e)
    {
        lock (_gate)
        {
            if (_projects.TryGetValue(e.Project.MarketId, out var known)
                && known.LastUpdated > e.Project.LastUpdated)
            {
                return;
            }

            _projects[e.Project.MarketId] = ApplyKnownStation(e.Project);
        }

        RaiseChanged();
    }

    private void OnStationIdentified(object? sender, StationIdentifiedEventArgs e)
    {
        var relevant = false;
        lock (_gate)
        {
            _stations[e.MarketId] = (e.StationName, e.StarSystem, e.SiteType);

            // Docked events arrive before or after the depot event, in no guaranteed order.
            if (_projects.TryGetValue(e.MarketId, out var project))
            {
                _projects[e.MarketId] = ApplyKnownStation(project);
                relevant = true;
            }
        }

        if (relevant) RaiseChanged();
    }

    private void OnCommodityPurchased(object? sender, CommodityPurchasedEventArgs e)
    {
        lock (_gate)
        {
            var key = (e.MarketId, e.Commodity);
            _stockSold.TryGetValue(key, out var sold);
            _stockSold[key] = sold + e.Count;
        }

        // Instant feedback; Cargo.json confirms it a second or two later.
        _cargo.ApplyPurchase(e.Commodity, e.Count);
    }

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        lock (_gate)
        {
            _isDocked = e.IsDocked;
            _dockedMarketId = e.IsDocked ? e.MarketId : null;
            if (!string.IsNullOrWhiteSpace(e.StarSystem)) _currentStarSystem = e.StarSystem;
        }

        RaiseChanged();
    }

    private void OnMarketUpdated(object? sender, MarketSnapshot e)
    {
        lock (_gate)
        {
            // A fresh read already accounts for everything bought so far.
            var stale = _stockSold.Keys.Where(key => key.MarketId == e.MarketId).ToList();
            foreach (var key in stale) _stockSold.Remove(key);

            // Opening the market proves the ship is docked there.
            _isDocked = true;
            _dockedMarketId = e.MarketId;
            if (!string.IsNullOrWhiteSpace(e.StarSystem)) _currentStarSystem = e.StarSystem;
        }

        RaiseChanged();
    }

    private void OnShipChanged(object? sender, ShipChangedEventArgs e)
    {
        lock (_gate)
        {
            _holdCapacity = e.CargoCapacity;
            _jumpRange = e.JumpRange;
        }

        RaiseChanged();
    }

    private void OnCargoChanged(object? sender, EventArgs e) => RaiseChanged();

    private ColonyProject ApplyKnownStation(ColonyProject project)
    {
        if (!_stations.TryGetValue(project.MarketId, out var identity)) return project;

        return project with
        {
            StationName = identity.Station ?? project.StationName,
            StarSystem = identity.System ?? project.StarSystem,
            SiteType = identity.SiteType ?? project.SiteType,
        };
    }

    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
