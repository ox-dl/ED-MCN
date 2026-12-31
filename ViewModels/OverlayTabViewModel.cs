using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ED_MCN.ViewModels;

/// <summary>One overlay tab: a construction site, or every site when MarketId is null.</summary>
public sealed partial class OverlayTabViewModel : ObservableObject
{
    private readonly Action<long?> _select;

    [ObservableProperty] private string _displayName = string.Empty;
    [ObservableProperty] private bool _isSelected;

    public OverlayTabViewModel(long? marketId, Action<long?> select)
    {
        MarketId = marketId;
        _select = select;
    }

    public long? MarketId { get; }

    [RelayCommand]
    private void Select() => _select(MarketId);
}
