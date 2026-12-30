using System;

namespace ED_MCN.Models;

/// <summary>A station selling a commodity, per Spansh. Crowd-sourced: check UpdatedAt.</summary>
public sealed record SupplySource
{
    public required string StationName { get; init; }
    public required string SystemName { get; init; }

    /// <summary>Light years from the reference system used for the search.</summary>
    public double DistanceLy { get; init; }

    /// <summary>Light seconds from the system entry point.</summary>
    public double DistanceToArrivalLs { get; init; }

    public int Supply { get; init; }
    public int BuyPrice { get; init; }
    public bool HasLargePad { get; init; }
    public bool IsFleetCarrier { get; init; }
    public DateTime? UpdatedAt { get; init; }

    public TimeSpan? Age => UpdatedAt is null ? null : DateTime.UtcNow - UpdatedAt.Value;
}
