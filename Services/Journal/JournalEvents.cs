using System;
using ED_MCN.Models;

namespace ED_MCN.Services.Journal;

public sealed class ColonyProjectUpdatedEventArgs(ColonyProject project) : EventArgs
{
    public ColonyProject Project { get; } = project;
}

public sealed class StationIdentifiedEventArgs(long marketId, string? stationName, string? starSystem, string? siteType)
    : EventArgs
{
    public long MarketId { get; } = marketId;
    public string? StationName { get; } = stationName;
    public string? StarSystem { get; } = starSystem;

    /// <summary>Null for anything but a construction site.</summary>
    public string? SiteType { get; } = siteType;
}

public sealed class ShipChangedEventArgs(int cargoCapacity, JumpRange? jumpRange) : EventArgs
{
    public int CargoCapacity { get; } = cargoCapacity;

    /// <summary>Null when it cannot be worked out.</summary>
    public JumpRange? JumpRange { get; } = jumpRange;
}

public sealed class CommodityPurchasedEventArgs(long marketId, Models.CommodityId commodity, int count) : EventArgs
{
    public long MarketId { get; } = marketId;
    public Models.CommodityId Commodity { get; } = commodity;
    public int Count { get; } = count;
}

public sealed class LocationChangedEventArgs(bool isDocked, long? marketId, string? starSystem) : EventArgs
{
    public bool IsDocked { get; } = isDocked;
    public long? MarketId { get; } = marketId;
    public string? StarSystem { get; } = starSystem;
}
