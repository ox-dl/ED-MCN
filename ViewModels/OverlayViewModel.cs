using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using ED_MCN.Services.Colonies;
using ED_MCN.Services.Ui;

namespace ED_MCN.ViewModels;

public sealed partial class OverlayViewModel : ObservableObject, IDisposable
{
    private readonly IColonyRegistry _registry;
    private readonly ColonySelection _selection;
    private readonly IUiDispatcher _dispatcher;

    [ObservableProperty] private string _stationLabel = string.Empty;
    [ObservableProperty] private string _emptyMessage = string.Empty;
    [ObservableProperty] private bool _hasLines;
    [ObservableProperty] private bool _hasStationDemands;
    [ObservableProperty] private bool _isPinned;
    [ObservableProperty] private OverlayTabViewModel _selectedTab;

    public OverlayViewModel(IColonyRegistry registry, ColonySelection selection, IUiDispatcher dispatcher)
    {
        _registry = registry;
        _selection = selection;
        _dispatcher = dispatcher;
        AllTab = new OverlayTabViewModel(null, SelectTab) { DisplayName = "All" };
        _selectedTab = AllTab;

        _registry.Changed += OnRegistryChanged;
        _selection.Changed += OnSelectionChanged;
        Refresh();
    }

    public OverlayTabViewModel AllTab { get; }

    public ObservableCollection<OverlayTabViewModel> Tabs { get; } = new();

    public ObservableCollection<CommodityDemandViewModel> Lines { get; } = new();

    /// <summary>Ignores the open tab: an empty one must not hide the panel.</summary>
    public bool IsPanelVisible => HasStationDemands || IsPinned;

    public void Dispose()
    {
        _registry.Changed -= OnRegistryChanged;
        _selection.Changed -= OnSelectionChanged;
    }

    partial void OnHasStationDemandsChanged(bool value) => OnPropertyChanged(nameof(IsPanelVisible));

    partial void OnIsPinnedChanged(bool value) => OnPropertyChanged(nameof(IsPanelVisible));

    private void OnRegistryChanged(object? sender, EventArgs e) => _dispatcher.Invoke(Refresh);

    private void OnSelectionChanged(object? sender, EventArgs e) => Refresh();

    private void SelectTab(long? marketId) => _selection.MarketId = marketId;

    private void Refresh()
    {
        RefreshTabs();

        var allDemands = _registry.GetStationDemands();
        var demands = SelectedTab == AllTab
            ? allDemands
            : _registry.GetStationDemands(SelectedTab.MarketId);

        Lines.Clear();
        foreach (var demand in demands) Lines.Add(new CommodityDemandViewModel(demand));

        HasStationDemands = allDemands.Count > 0;

        var market = _registry.CurrentMarket;
        StationLabel = market?.StationName ?? string.Empty;

        HasLines = Lines.Count > 0;
        EmptyMessage = market is null ? "No current market" : "Nothing to buy here";
    }

    private void RefreshTabs()
    {
        var sites = _registry.Projects.Where(p => p.IsActive).ToList();

        // Rebuilt only when the sites change: replacing a tab mid-click would lose the click.
        var ids = sites.Select(p => (long?)p.MarketId).ToList();
        if (!Tabs.Select(tab => tab.MarketId).SequenceEqual(ids))
        {
            Tabs.Clear();
            foreach (var id in ids) Tabs.Add(new OverlayTabViewModel(id, SelectTab));
        }

        // A finished site has no tab: the overlay falls back to All.
        SelectedTab = Tabs.FirstOrDefault(tab => tab.MarketId == _selection.MarketId) ?? AllTab;

        AllTab.IsSelected = SelectedTab == AllTab;
        foreach (var tab in Tabs)
        {
            tab.DisplayName = sites.FirstOrDefault(p => p.MarketId == tab.MarketId)?.DisplayName ?? string.Empty;
            tab.IsSelected = tab == SelectedTab;
        }
    }
}
