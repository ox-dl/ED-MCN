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

    /// <summary>Null when not docked.</summary>
    DockedStation? CurrentStation { get; }

    string? CurrentStarSystem { get; }

    /// <summary>Units in the ship hold, whatever they are.</summary>
    int HoldUnits { get; }

    /// <summary>Null until the game tells.</summary>
    int? HoldCapacity { get; }

    /// <summary>Null until the game tells.</summary>
    JumpRange? JumpRange { get; }

    event EventHandler? Changed;

    /// <summary>Needed, on sale here and not in the hold yet. One site only when its MarketID is given.</summary>
    IReadOnlyList<CommodityDemand> GetStationDemands(long? projectMarketId = null);

    /// <summary>Everything still missing, on sale here or not. One site only when its MarketID is given.</summary>
    IReadOnlyList<CommodityDemand> GetAllDemands(long? projectMarketId = null);

    void Start();

    void Stop();
}
