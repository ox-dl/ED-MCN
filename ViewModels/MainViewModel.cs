using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ED_MCN.Models;
using ED_MCN.Services.Colonies;
using ED_MCN.Services.Game;
using ED_MCN.Services.Spansh;
using ED_MCN.Services.Ui;

namespace ED_MCN.ViewModels;

/// <summary>Main window: colonies, what is still missing, and where to buy it.</summary>
public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    /// <summary>Ask for a tenth of what is missing: 100 units is noise against 19 000. Bounded.</summary>
    private const int MinimumSupplyFloor = 100;
    private const int MaximumSupplyFloor = 5000;

    /// <summary>
    /// Journal updates come in bursts, above all at launch: search once they pause.
    /// Clicks never wait.
    /// </summary>
    private static readonly TimeSpan JournalPause = TimeSpan.FromSeconds(1);

    private readonly IColonyRegistry _registry;
    private readonly IUiDispatcher _dispatcher;
    private readonly IOverlayController _overlay;
    private readonly IGameFileLocator _locator;
    private readonly ISpanshService _spansh;
    private readonly IClipboardService _clipboard;

    private CancellationTokenSource? _sourceLookup;
    private CommodityId _selectedCommodity;
    private bool _isRebuildingNeeds;

    /// <summary>Search running or displayed. The listed suppliers always match its commodity.</summary>
    private SupplyLookup? _lookup;

    /// <summary>Colony the needs are restricted to, null for All.</summary>
    private long? _selectedProjectId;

    /// <summary>Last supplier clicked: the list is rebuilt on every refresh.</summary>
    private SupplySourceViewModel? _selectedSource;

    [ObservableProperty] private string _stationLabel = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private OverlayMode _overlayMode = OverlayMode.Auto;
    [ObservableProperty] private bool _isAllSelected = true;
    [ObservableProperty] private int _activeProjectCount;
    [ObservableProperty] private int _totalRemainingUnits;
    [ObservableProperty] private DateTime? _lastUpdated;
    [ObservableProperty] private CommodityDemandViewModel? _selectedDemand;
    [ObservableProperty] private bool _isSearchingSources;
    [ObservableProperty] private string _sourcesMessage = "Pick a commodity to find where to buy it.";
    [ObservableProperty] private bool _includeFleetCarriers;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsUnder7Days), nameof(IsUnder15Days))]
    private int _maximumAgeDays = ISpanshService.DefaultMaximumAgeDays;

    public MainViewModel(
        IColonyRegistry registry,
        IUiDispatcher dispatcher,
        IOverlayController overlay,
        IGameFileLocator locator,
        ISpanshService spansh,
        IClipboardService clipboard)
    {
        _registry = registry;
        _dispatcher = dispatcher;
        _overlay = overlay;
        _locator = locator;
        _spansh = spansh;
        _clipboard = clipboard;

        _registry.Changed += OnRegistryChanged;
        Refresh();
    }

    public ObservableCollection<ColonyProjectViewModel> Projects { get; } = new();

    /// <summary>What the selected colony, or all of them, still misses. Selecting one drives the supply search.</summary>
    public ObservableCollection<CommodityDemandViewModel> Needs { get; } = new();

    public ObservableCollection<SupplySourceViewModel> SupplySources { get; } = new();

    /// <summary>Age filters, one at a time. Switching the active one off restores the default.</summary>
    public bool IsUnder7Days
    {
        get => MaximumAgeDays == 7;
        set => MaximumAgeDays = value ? 7 : ISpanshService.DefaultMaximumAgeDays;
    }

    /// <inheritdoc cref="IsUnder7Days"/>
    public bool IsUnder15Days
    {
        get => MaximumAgeDays == 15;
        set => MaximumAgeDays = value ? 15 : ISpanshService.DefaultMaximumAgeDays;
    }

    public bool HasProjects => Projects.Count > 0;

    public void Dispose()
    {
        _registry.Changed -= OnRegistryChanged;
        _sourceLookup?.Cancel();
        _sourceLookup?.Dispose();
    }

    [RelayCommand]
    private void CycleOverlayMode() => OverlayMode = OverlayMode switch
    {
        OverlayMode.Auto => OverlayMode.Fixed,
        OverlayMode.Fixed => OverlayMode.Off,
        _ => OverlayMode.Auto,
    };

    /// <summary>Restricts the needs to one colony, or shows them all when given null.</summary>
    [RelayCommand]
    private void SelectProject(ColonyProjectViewModel? project)
    {
        _selectedProjectId = project?.MarketId;
        RebuildNeeds();
        _ = LoadSupplySourcesAsync(TimeSpan.Zero);
        StatusMessage = BuildStatusMessage();
    }

    partial void OnOverlayModeChanged(OverlayMode value) => _overlay.Apply(value);

    partial void OnSelectedDemandChanged(CommodityDemandViewModel? value)
    {
        // Rebuilding the list moves the selection around; only a click gets past this point.
        if (_isRebuildingNeeds) return;

        _selectedCommodity = value?.Commodity ?? default;
        _ = LoadSupplySourcesAsync(TimeSpan.Zero);
    }

    partial void OnIncludeFleetCarriersChanged(bool value) => _ = LoadSupplySourcesAsync(TimeSpan.Zero);

    partial void OnMaximumAgeDaysChanged(int value) => _ = LoadSupplySourcesAsync(TimeSpan.Zero);

    private async Task LoadSupplySourcesAsync(TimeSpan delay)
    {
        if (SelectedDemand is not { } demand)
        {
            CancelLookup();
            ClearSupplySources();
            SourcesMessage = "Pick a commodity to find where to buy it.";
            return;
        }

        // Nearest to where the ship is; failing that, nearest to the colony that needs it most.
        var reference = _registry.CurrentStarSystem ?? demand.PrimaryColonySystem;
        if (string.IsNullOrWhiteSpace(reference))
        {
            CancelLookup();
            ClearSupplySources();
            SourcesMessage = "No reference system known yet - jump or dock once.";
            return;
        }

        var floor = Math.Clamp(demand.Outstanding / 10, MinimumSupplyFloor, MaximumSupplyFloor);
        var lookup = new SupplyLookup(demand.Commodity, reference, floor, IncludeFleetCarriers, MaximumAgeDays);

        // This journal update changes nothing to the search.
        var isJournalUpdate = delay > TimeSpan.Zero;
        if (isJournalUpdate && lookup == _lookup) return;

        // Suppliers of the same commodity stay on screen until the new ones arrive.
        var keepSources = isJournalUpdate && _lookup?.Commodity == lookup.Commodity;

        CancelLookup();
        _lookup = lookup;
        if (!keepSources)
        {
            ClearSupplySources();
            SourcesMessage = $"Searching around {reference}...";
        }

        var cts = new CancellationTokenSource();
        _sourceLookup = cts;
        IsSearchingSources = true;

        try
        {
            await Task.Delay(delay, cts.Token).ConfigureAwait(true);

            var sources = await _spansh.FindSuppliersAsync(
                demand.Commodity, reference, floor, lookup.IncludeFleetCarriers, lookup.MaximumAgeDays, cts.Token)
                .ConfigureAwait(true);

            // Superseded by a newer lookup.
            if (cts.IsCancellationRequested) return;

            var fellBack = false;
            if (sources.Count == 0 && floor > 1)
            {
                // Nothing stocks that much nearby: show the small suppliers rather than nothing.
                fellBack = true;
                sources = await _spansh.FindSuppliersAsync(
                    demand.Commodity, reference, 1, lookup.IncludeFleetCarriers, lookup.MaximumAgeDays, cts.Token)
                    .ConfigureAwait(true);
            }

            if (cts.IsCancellationRequested) return;

            // Possibly a network failure: let the next journal update try again.
            if (sources.Count == 0) _lookup = null;

            ClearSupplySources();
            foreach (var source in sources)
            {
                SupplySources.Add(new SupplySourceViewModel(source, _clipboard)
                {
                    IsSelected = source.StationName == _selectedSource?.StationName
                                 && source.SystemName == _selectedSource.SystemName,
                });
            }

            SourcesMessage = sources.Count switch
            {
                0 => $"Spansh knows no station selling {demand.DisplayName} near {reference} in the last {MaximumAgeDays} days.",
                _ when fellBack =>
                    $"{sources.Count} stations near {reference} - none stock {floor:N0}+, showing small suppliers",
                _ => $"{sources.Count} stations near {reference} stocking {floor:N0}+ - Spansh data under {MaximumAgeDays} days old",
            };
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer lookup.
        }
        finally
        {
            if (!cts.IsCancellationRequested) IsSearchingSources = false;
        }
    }

    private void CancelLookup()
    {
        _sourceLookup?.Cancel();
        _sourceLookup?.Dispose();
        _sourceLookup = null;
        _lookup = null;
    }

    private void ClearSupplySources()
    {
        _selectedSource = SupplySources.FirstOrDefault(source => source.IsSelected) ?? _selectedSource;
        SupplySources.Clear();
    }

    private void OnRegistryChanged(object? sender, EventArgs e) => _dispatcher.Invoke(Refresh);

    private void Refresh()
    {
        var market = _registry.CurrentMarket;
        var projects = _registry.Projects;

        MergeProjects();
        RebuildNeeds();
        _ = LoadSupplySourcesAsync(JournalPause);

        StationLabel = market is null
            ? "Not docked - no current market"
            : $"{market.StationName} - {market.StarSystem}";

        ActiveProjectCount = projects.Count(p => p.IsActive);
        TotalRemainingUnits = projects
            .Where(p => p.IsActive)
            .Sum(p => p.ResourcesRequired.Sum(r => r.RemainingAmount));
        LastUpdated = projects.Count == 0 ? null : projects.Max(p => p.LastUpdated);

        StatusMessage = BuildStatusMessage();

        OnPropertyChanged(nameof(HasProjects));
    }

    /// <summary>Updates existing rows in place and only adds or removes what actually changed.</summary>
    private void MergeProjects()
    {
        var incoming = _registry.Projects;
        var market = _registry.CurrentMarket;

        for (var i = Projects.Count - 1; i >= 0; i--)
        {
            if (incoming.All(p => p.MarketId != Projects[i].MarketId)) Projects.RemoveAt(i);
        }

        for (var index = 0; index < incoming.Count; index++)
        {
            var project = incoming[index];
            var existing = Projects.FirstOrDefault(vm => vm.MarketId == project.MarketId);

            if (existing is null)
            {
                Projects.Insert(Math.Min(index, Projects.Count), new ColonyProjectViewModel(project, market));
            }
            else
            {
                existing.Update(project, market);
            }
        }
    }

    private void RebuildNeeds()
    {
        _isRebuildingNeeds = true;
        try
        {
            Needs.Clear();
            foreach (var demand in _registry.GetAllDemands(_selectedProjectId))
            {
                Needs.Add(new CommodityDemandViewModel(demand));
            }

            // Keep the user's selection while it is still listed, otherwise take the biggest shortfall
            // so the supply column is never empty.
            SelectedDemand = Needs.FirstOrDefault(need => need.Commodity.Equals(_selectedCommodity))
                             ?? Needs.FirstOrDefault();
            _selectedCommodity = SelectedDemand?.Commodity ?? default;
        }
        finally
        {
            _isRebuildingNeeds = false;
        }
    }

    private string BuildStatusMessage()
    {
        if (!_locator.DirectoryExists)
        {
            // Deliberately not the full path: it carries the Windows user name on screenshots.
            return "Elite Dangerous data folder not found under Saved Games.";
        }

        if (Projects.Count == 0)
        {
            return "No construction site seen yet - visit one of your colony depots in game.";
        }

        var here = Needs.Count(need => need.UnitsToBuy > 0);
        return _registry.CurrentMarket is null
            ? "Dock at a station and open the Commodities Market."
            : $"{here} of {Needs.Count} missing commodities are on sale here.";
    }

    /// <summary>Everything a supply search depends on.</summary>
    private sealed record SupplyLookup(
        CommodityId Commodity, string Reference, int Floor, bool IncludeFleetCarriers, int MaximumAgeDays);
}
