using System;
using System.Collections.Generic;

namespace ED_MCN.Models;

public sealed record ColonyShare(ColonyProject Project, int RemainingAmount);

public sealed record CommodityDemand
{
    public required CommodityId Commodity { get; init; }
    public required string DisplayName { get; init; }
    public int BuyPrice { get; init; }
    public int StationStock { get; init; }

    /// <summary>Units already in the hold, so they are not bought twice.</summary>
    public int InHold { get; init; }

    public bool IsSoldHere { get; init; }

    public IReadOnlyList<ColonyShare> Colonies { get; init; } = Array.Empty<ColonyShare>();

    public int TotalRemaining
    {
        get
        {
            var total = 0;
            foreach (var share in Colonies) total += share.RemainingAmount;
            return total;
        }
    }

    /// <summary>Still to be sourced once the hold is taken into account.</summary>
    public int Outstanding => Math.Max(0, TotalRemaining - InHold);

    public int UnitsToBuy => Math.Min(Outstanding, StationStock);
}
