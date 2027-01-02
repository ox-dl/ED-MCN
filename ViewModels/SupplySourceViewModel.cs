using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ED_MCN.Models;
using ED_MCN.Services.Ui;

namespace ED_MCN.ViewModels;

public sealed partial class SupplySourceViewModel : ObservableObject
{
    private static readonly TimeSpan CopiedFeedback = TimeSpan.FromSeconds(1);

    private readonly SupplySource _source;
    private readonly IClipboardService _clipboard;

    [ObservableProperty] private bool _isCopied;

    [ObservableProperty] private bool _isSelected;

    /// <summary>Of the current ship. Null until the game tells.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasJumpRange), nameof(UnladenJumps), nameof(LadenJumps))]
    private JumpRange? _jumpRange;

    public SupplySourceViewModel(SupplySource source, IClipboardService clipboard)
    {
        _source = source;
        _clipboard = clipboard;
    }

    public string StationName => _source.StationName;

    public string? StationType => _source.StationType;

    public string SystemName => _source.SystemName;

    public string DistanceLabel => $"{_source.DistanceLy:N0} ly";

    public bool HasJumpRange => JumpRange is not null;

    public int UnladenJumps => CountJumps(JumpRange?.UnladenLy);

    public int LadenJumps => CountJumps(JumpRange?.LadenLy);

    public bool HasLargePad => _source.HasLargePad;

    public bool IsFleetCarrier => _source.IsFleetCarrier;

    public string AgeLabel => _source.Age switch
    {
        null => "unknown",
        { TotalHours: < 1 } age => $"{age.TotalMinutes:N0} min ago",
        { TotalDays: < 1 } age => $"{age.TotalHours:N0} h ago",
        var age => $"{age!.Value.TotalDays:N0} d ago",
    };

    public bool IsStale => _source.Age is { TotalDays: > 7 };

    private int CountJumps(double? rangeLy) =>
        rangeLy is { } range ? JumpRange.CountJumps(_source.DistanceLy, range) : 0;

    /// <summary>System name alone: the galaxy map search does not match stations.</summary>
    [RelayCommand]
    private async Task CopySystemAsync()
    {
        if (!_clipboard.TryCopy(SystemName)) return;

        IsCopied = true;
        await Task.Delay(CopiedFeedback).ConfigureAwait(true);
        IsCopied = false;
    }
}
