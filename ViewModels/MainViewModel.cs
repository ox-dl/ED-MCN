using System;
using System.Collections.ObjectModel;
using System.Globalization;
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

public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    /// <summary>Ask for a tenth of what is missing: 100 units is noise against 19 000. Bounded.</summary>
    private const int MinimumSupplyFloor = 100;
    private const int MaximumSupplyFloor = 5000;

    /// <summary>Journal updates come in bursts: search once they pause. Clicks never wait.</summary>
    private static readonly TimeSpan JournalPause = TimeSpan.FromMilliseconds(300);

    private readonly IColonyRegistry _registry;
    private readonly ColonySelection _selection;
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

    private SupplySourceViewModel? _selectedSource;

    [ObservableProperty] private string _stationLabel = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private OverlayMode _overlayMode = OverlayMode.Auto;
    [ObservableProperty] private bool _isAllSelected = true;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveProjectUnit))]
    private int _activeProjectCount;

    [ObservableProperty] private int _totalRemainingUnits;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHoldFull))]
    private int _holdUnits;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHoldFull), nameof(HasHold))]
    private int _holdCapacity;

    [ObservableProperty] private DateTime? _lastUpdated;
    [ObservableProperty] private CommodityDemandViewModel? _selectedDemand;
    [ObservableProperty] private bool _isSearchingSources;
    [ObservableProperty] private string _sourcesMessage = "Pick a commodity to find where to buy it.";
    [ObservableProperty] private bool _includeFleetCarriers;
    [ObservableProperty] private bool _onlyLargePads;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsUnder7Days), nameof(IsUnder15Days), nameof(SourcesOrigin))]
    private int _maximumAgeDays = ISpanshService.DefaultMaximumAgeDays;

    public MainViewModel(
        IColonyRegistry registry,
        ColonySelection selection,
        IUiDispatcher dispatcher,
        IOverlayController overlay,
        IGameFileLocator locator,
        ISpanshService spansh,
        IClipboardService clipboard)
    {
        _registry = registry;
        _selection = selection;
        _dispatcher = dispatcher;
        _overlay = overlay;
        _locator = locator;
        _spansh = spansh;
        _clipboard = clipboard;

        _registry.Changed += OnRegistryChanged;
        _selection.Changed += OnSelectionChanged;
        Refresh();
    }

    public ObservableCollection<ColonyProjectViewModel> Projects { get; } = new();

    public ObservableCollection<CommodityDemandViewModel> Needs { get; } = new();

    public ObservableCollection<SupplySourceViewModel> SupplySources { get; } = new();

    /// <summary>Age filters, one at a time. Switching the active one off restores the default.</summary>
    public bool IsUnder7Days
    {
        get => MaximumAgeDays == 7;
        set => MaximumAgeDays = value ? 7 : ISpanshService.DefaultMaximumAgeDays;
    }

    public bool IsUnder15Days
    {
        get => MaximumAgeDays == 15;
        set => MaximumAgeDays = value ? 15 : ISpanshService.DefaultMaximumAgeDays;
    }

    public string SourcesOrigin => $"Spansh <{MaximumAgeDays} days";

    public string Version { get; } = typeof(MainViewModel).Assembly.GetName().Version?.ToString(3) ?? string.Empty;

    public string ActiveProjectUnit => ActiveProjectCount == 1 ? "colony" : "colonies";

    public bool HasProjects => Projects.Count > 0;

    /// <summary>False until the capacity is known, or for a ship without cargo racks.</summary>
    public bool HasHold => HoldCapacity > 0;

    public bool IsHoldFull => HasHold && HoldUnits >= HoldCapacity;

    public void Dispose()
    {
        _registry.Changed -= OnRegistryChanged;
        _selection.Changed -= OnSelectionChanged;
        _sourceLookup?.Cancel();
        _sourceLookup?.Dispose();
    }

    [RelayCommand]
    private void CycleOverlayMode() => OverlayMode = OverlayMode switch
    {
        OverlayMode.Auto => OverlayMode.On,
        OverlayMode.On => OverlayMode.Off,
        _ => OverlayMode.Auto,
    };

    [RelayCommand]
    private void SelectProject(ColonyProjectViewModel? project) => _selection.MarketId = project?.MarketId;

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        IsAllSelected = _selection.MarketId is null;
        foreach (var project in Projects) project.IsSelected = project.MarketId == _selection.MarketId;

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

    partial void OnOnlyLargePadsChanged(bool value) => _ = LoadSupplySourcesAsync(TimeSpan.Zero);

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
        var lookup = new SupplyLookup(
            demand.Commodity, reference, floor, IncludeFleetCarriers, OnlyLargePads, MaximumAgeDays);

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

            var search = await _spansh.FindSuppliersAsync(
                demand.Commodity, reference, floor, lookup.IncludeFleetCarriers, lookup.OnlyLargePads,
                lookup.MaximumAgeDays, cts.Token)
                .ConfigureAwait(true);

            if (cts.IsCancellationRequested) return;

            var fellBack = false;
            if (search is { Status: SupplySearchStatus.Completed, Sources.Count: 0 } && floor > 1)
            {
                fellBack = true;
                search = await _spansh.FindSuppliersAsync(
                    demand.Commodity, reference, 1, lookup.IncludeFleetCarriers, lookup.OnlyLargePads,
                    lookup.MaximumAgeDays, cts.Token)
                    .ConfigureAwait(true);
            }

            if (cts.IsCancellationRequested) return;

            // Let the next journal update try again.
            if (search.Status == SupplySearchStatus.NoAnswer) _lookup = null;

            ClearSupplySources();
            foreach (var source in search.Sources)
            {
                SupplySources.Add(new SupplySourceViewModel(source, _clipboard)
                {
                    IsSelected = source.StationName == _selectedSource?.StationName
                                 && source.SystemName == _selectedSource.SystemName,
                    JumpRange = _registry.JumpRange,
                });
            }

            SourcesMessage = search switch
            {
                { Status: SupplySearchStatus.NoAnswer } => "Spansh did not answer - try again later",
                { Status: SupplySearchStatus.Refused } => $"Spansh cannot search around {reference}",
                { Sources.Count: 0 } => $"No station known to sell {demand.DisplayName} near {reference}",
                _ when fellBack => $"{search.Sources.Count} stations near {reference}, small stocks only",
                _ => $"{search.Sources.Count} stations near {reference}",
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

        StationLabel = BuildStationLabel(market);

        ActiveProjectCount = projects.Count(p => p.IsActive);
        TotalRemainingUnits = projects
            .Where(p => p.IsActive)
            .Sum(p => p.ResourcesRequired.Sum(r => r.RemainingAmount));
        HoldUnits = _registry.HoldUnits;
        HoldCapacity = _registry.HoldCapacity ?? 0;
        foreach (var source in SupplySources) source.JumpRange = _registry.JumpRange;
        LastUpdated = projects.Count == 0 ? null : projects.Max(p => p.LastUpdated);

        StatusMessage = BuildStatusMessage();

        OnPropertyChanged(nameof(HasProjects));
    }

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
            foreach (var demand in _registry.GetAllDemands(_selection.MarketId))
            {
                Needs.Add(new CommodityDemandViewModel(demand));
            }

            SelectedDemand = Needs.FirstOrDefault(need => need.Commodity.Equals(_selectedCommodity))
                             ?? Needs.FirstOrDefault();
            _selectedCommodity = SelectedDemand?.Commodity ?? default;
        }
        finally
        {
            _isRebuildingNeeds = false;
        }
    }

    private string BuildStationLabel(MarketSnapshot? market)
    {
        if (_registry.CurrentStation is not { } station) return "Not docked - No current market";

        // The market also names the station, if the journal did not.
        var parts = new[] { station.StarSystem ?? market?.StarSystem, station.StationName ?? market?.StationName };
        return string.Join(" - ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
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

        var station = _registry.CurrentStation;
        if (station is null) return "Dock at a station and open the Commodities Market.";

        if (station.Site is { } site)
        {
            if (site.ConstructionComplete) return "Construction site - completed.";
            if (site.ConstructionFailed) return "Construction site - failed.";

            var missing = site.ResourcesRequired.Sum(resource => resource.RemainingAmount);
            return string.Create(
                CultureInfo.InvariantCulture, $"Construction site - {missing:N0} units still missing.");
        }

        if (_registry.CurrentMarket is null) return "Open the Commodities Market to see what is on sale here.";

        var here = Needs.Count(need => need.UnitsToBuy > 0);
        return $"{here} of {Needs.Count} missing commodities are on sale here.";
    }

    private sealed record SupplyLookup(
        CommodityId Commodity, string Reference, int Floor, bool IncludeFleetCarriers, bool OnlyLargePads,
        int MaximumAgeDays);
}
