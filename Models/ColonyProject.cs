using System;
using System.Collections.Generic;

namespace ED_MCN.Models;

/// <summary>Construction site. StarSystem and StationName are joined in from Docked/Location.</summary>
public sealed record ColonyProject
{
    public required long MarketId { get; init; }
    public string? StarSystem { get; init; }
    public string? StationName { get; init; }
    public DateTime LastUpdated { get; init; }
    public double ConstructionProgress { get; init; }
    public bool ConstructionComplete { get; init; }
    public bool ConstructionFailed { get; init; }
    public IReadOnlyList<CommodityRequirement> ResourcesRequired { get; init; } = Array.Empty<CommodityRequirement>();

    /// <summary>True while the site still accepts deliveries.</summary>
    public bool IsActive => !ConstructionComplete && !ConstructionFailed;

    public string DisplayName => string.IsNullOrWhiteSpace(StationName)
        ? $"Construction site {MarketId}"
        : StationName!;
}
