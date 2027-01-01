using System;
using System.Collections.Generic;

namespace ED_MCN.Models;

/// <summary>Construction site. StarSystem, StationName and SiteType are joined in from Docked/Location.</summary>
public sealed record ColonyProject
{
    public required long MarketId { get; init; }
    public string? StarSystem { get; init; }
    public string? StationName { get; init; }

    /// <summary>E.g. "Planetary Construction Depot". Not what is being built: the game does not tell.</summary>
    public string? SiteType { get; init; }

    public DateTime LastUpdated { get; init; }
    public double ConstructionProgress { get; init; }
    public bool ConstructionComplete { get; init; }
    public bool ConstructionFailed { get; init; }
    public IReadOnlyList<CommodityRequirement> ResourcesRequired { get; init; } = Array.Empty<CommodityRequirement>();

    public bool IsActive => !ConstructionComplete && !ConstructionFailed;

    public string DisplayName => string.IsNullOrWhiteSpace(StationName)
        ? $"Construction site {MarketId}"
        : StationName!;
}
