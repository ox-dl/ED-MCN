using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using ED_MCN.Services.Colonies;
using ED_MCN.Services.Ui;

namespace ED_MCN.ViewModels;

/// <summary>In-game overlay: one line per commodity on sale here that a colony needs.</summary>
public sealed partial class OverlayViewModel : ObservableObject, IDisposable
{
    private readonly IColonyRegistry _registry;
    private readonly IUiDispatcher _dispatcher;

    [ObservableProperty] private string _stationLabel = string.Empty;
    [ObservableProperty] private string _summaryLine = string.Empty;
    [ObservableProperty] private bool _hasLines;

    public OverlayViewModel(IColonyRegistry registry, IUiDispatcher dispatcher)
    {
        _registry = registry;
        _dispatcher = dispatcher;

        _registry.Changed += OnRegistryChanged;
        Refresh();
    }

    public ObservableCollection<CommodityDemandViewModel> Lines { get; } = new();

    public void Dispose() => _registry.Changed -= OnRegistryChanged;

    private void OnRegistryChanged(object? sender, EventArgs e) => _dispatcher.Invoke(Refresh);

    private void Refresh()
    {
        var demands = _registry.GetStationDemands();

        Lines.Clear();
        foreach (var demand in demands) Lines.Add(new CommodityDemandViewModel(demand));

        HasLines = Lines.Count > 0;

        var market = _registry.CurrentMarket;
        StationLabel = market?.StationName ?? string.Empty;

        SummaryLine = Lines.Count == 0
            ? "Nothing to buy here"
            : $"{Lines.Count} commodities - {Lines.Sum(l => l.UnitsToBuy):N0} units to buy";
    }
}
