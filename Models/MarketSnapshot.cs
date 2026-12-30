using System;
using System.Collections.Generic;

namespace ED_MCN.Models;

/// <summary>Market.json: rewritten each time the player opens the Commodities Market.</summary>
public sealed record MarketSnapshot
{
    public required long MarketId { get; init; }
    public required string StationName { get; init; }
    public required string StarSystem { get; init; }
    public DateTime Timestamp { get; init; }
    public IReadOnlyDictionary<CommodityId, MarketCommodity> Items { get; init; }
        = new Dictionary<CommodityId, MarketCommodity>();
}
