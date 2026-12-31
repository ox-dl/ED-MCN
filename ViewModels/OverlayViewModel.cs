using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using ED_MCN.Services.Colonies;
using ED_MCN.Services.Ui;

namespace ED_MCN.ViewModels;

/// <summary>In-game overlay: what to buy here, for every construction site or a single one.</summary>
public sealed partial class OverlayViewModel : ObservableObject, IDisposable
{
    private readonly IColonyRegistry _registry;
    private readonly IUiDispatcher _dispatcher;

    /// <summary>Site whose tab is open, null for All.</summary>
    private long? _selectedMarketId;

    [ObservableProperty] private string _stationLabel = string.Empty;
    [ObservableProperty] private string _summaryLine = string.Empty;
    [ObservableProperty] private bool _hasStationDemands;
    [ObservableProperty] private bool _isPinned;

    public OverlayViewModel(IColonyRegistry registry, IUiDispatcher dispatcher)
    {
        _registry = registry;
        _dispatcher = dispatcher;

        _registry.Changed += OnRegistryChanged;
        Refresh();
    }

    public ObservableCollection<OverlayTabViewModel> Tabs { get; } = new();

    public ObservableCollection<CommodityDemandViewModel> Lines { get; } = new();

    /// <summary>
    /// Depends on every site, not on the open tab: an empty tab must not hide the panel.
    /// Pinned keeps it up even with nothing to buy.
    /// </summary>
    public bool IsPanelVisible => HasStationDemands || IsPinned;

    public void Dispose() => _registry.Changed -= OnRegistryChanged;

    partial void OnHasStationDemandsChanged(bool value) => OnPropertyChanged(nameof(IsPanelVisible));

    partial void OnIsPinnedChanged(bool value) => OnPropertyChanged(nameof(IsPanelVisible));

    private void OnRegistryChanged(object? sender, EventArgs e) => _dispatcher.Invoke(Refresh);

    private void SelectTab(long? marketId)
    {
        _selectedMarketId = marketId;
        Refresh();
    }

    private void Refresh()
    {
        RefreshTabs();

        var allDemands = _registry.GetStationDemands();
        var demands = _selectedMarketId is null
            ? allDemands
            : _registry.GetStationDemands(_selectedMarketId);

        Lines.Clear();
        foreach (var demand in demands) Lines.Add(new CommodityDemandViewModel(demand));

        HasStationDemands = allDemands.Count > 0;

        var market = _registry.CurrentMarket;
        StationLabel = market?.StationName ?? string.Empty;

        SummaryLine = market is null
            ? "No current market"
            : Lines.Count == 0
                ? "Nothing to buy here"
                : $"{Lines.Count} commodities - {Lines.Sum(l => l.UnitsToBuy):N0} units to buy";
    }

    private void RefreshTabs()
    {
        var sites = _registry.Projects.Where(p => p.IsActive).ToList();

        // A finished site loses its tab.
        if (sites.All(p => p.MarketId != _selectedMarketId)) _selectedMarketId = null;

        // Rebuilt only when the sites change: replacing a tab mid-click would lose the click.
        var ids = sites.Select(p => (long?)p.MarketId).Prepend(null).ToList();
        if (!Tabs.Select(tab => tab.MarketId).SequenceEqual(ids))
        {
            Tabs.Clear();
            foreach (var id in ids) Tabs.Add(new OverlayTabViewModel(id, SelectTab));
        }

        foreach (var tab in Tabs)
        {
            tab.DisplayName = sites.FirstOrDefault(p => p.MarketId == tab.MarketId)?.DisplayName ?? "All";
            tab.IsSelected = tab.MarketId == _selectedMarketId;
        }
    }
}
