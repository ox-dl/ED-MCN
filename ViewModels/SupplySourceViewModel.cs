using System;
using ED_MCN.Models;

namespace ED_MCN.ViewModels;

/// <summary>One Spansh result: a station known to sell the selected commodity.</summary>
public sealed class SupplySourceViewModel
{
    private readonly SupplySource _source;

    public SupplySourceViewModel(SupplySource source) => _source = source;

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
}
