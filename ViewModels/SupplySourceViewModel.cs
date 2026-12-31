using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ED_MCN.Models;
using ED_MCN.Services.Ui;

namespace ED_MCN.ViewModels;

/// <summary>One Spansh result: a station known to sell the selected commodity.</summary>
public sealed partial class SupplySourceViewModel : ObservableObject
{
    private static readonly TimeSpan CopiedFeedback = TimeSpan.FromSeconds(1);

    private readonly SupplySource _source;
    private readonly IClipboardService _clipboard;

    [ObservableProperty] private bool _isCopied;

    /// <summary>Last one clicked, kept highlighted in the list.</summary>
    [ObservableProperty] private bool _isSelected;

    public SupplySourceViewModel(SupplySource source, IClipboardService clipboard)
    {
        _source = source;
        _clipboard = clipboard;
    }

    public string StationName => _source.StationName;

    public string SystemName => _source.SystemName;

    public string DistanceLabel => $"{_source.DistanceLy:N0} ly";

    public string ArrivalLabel => $"{_source.DistanceToArrivalLs:N0} ls";

    public int Supply => _source.Supply;

    public int BuyPrice => _source.BuyPrice;

    public bool HasLargePad => _source.HasLargePad;

    public bool IsFleetCarrier => _source.IsFleetCarrier;

    /// <summary>Crowd-sourced data: its age decides whether to trust it.</summary>
    public string AgeLabel => _source.Age switch
    {
        null => "unknown",
        { TotalHours: < 1 } age => $"{age.TotalMinutes:N0} min ago",
        { TotalDays: < 1 } age => $"{age.TotalHours:N0} h ago",
        var age => $"{age!.Value.TotalDays:N0} d ago",
    };

    public bool IsStale => _source.Age is { TotalDays: > 7 };

    /// <summary>
    /// Copies the system name alone: the in-game galaxy map search only matches systems,
    /// so appending the station would make the search fail.
    /// </summary>
    [RelayCommand]
    private async Task CopySystemAsync()
    {
        if (!_clipboard.TryCopy(SystemName)) return;

        IsCopied = true;
        await Task.Delay(CopiedFeedback).ConfigureAwait(true);
        IsCopied = false;
    }
}
