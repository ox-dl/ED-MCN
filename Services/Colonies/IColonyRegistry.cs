using System;
using System.Collections.Generic;
using ED_MCN.Models;

namespace ED_MCN.Services.Colonies;

/// <summary>Live session state: colonies, current market, ship hold. Nothing is persisted.</summary>
public interface IColonyRegistry
{
    IReadOnlyList<ColonyProject> Projects { get; }

    /// <summary>Market of the station the ship is docked at, or null once it leaves.</summary>
    MarketSnapshot? CurrentMarket { get; }

    /// <summary>Where the ship is, used as the reference point for supply searches.</summary>
    string? CurrentStarSystem { get; }

    event EventHandler? Changed;

    /// <summary>
    /// What to buy here: needed by a colony, on sale, and not already in the hold.
    /// Restricted to one construction site when its MarketID is given.
    /// </summary>
    IReadOnlyList<CommodityDemand> GetStationDemands(long? projectMarketId = null);

    /// <summary>
    /// Every unmet requirement across active colonies, whether or not it is on sale here.
    /// Restricted to one construction site when its MarketID is given.
    /// </summary>
    IReadOnlyList<CommodityDemand> GetAllDemands(long? projectMarketId = null);

    void Start();

    void Stop();
}
