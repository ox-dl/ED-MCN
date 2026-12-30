using System;
using System.Linq;
using ED_MCN.Models;

namespace ED_MCN.ViewModels;

/// <summary>One commodity a colony still needs. Immutable: replaced on every refresh.</summary>
public sealed class CommodityDemandViewModel
{
    private readonly CommodityDemand _demand;

    public CommodityDemandViewModel(CommodityDemand demand) => _demand = demand;

    public CommodityId Commodity => _demand.Commodity;

    public string DisplayName => _demand.DisplayName;

    /// <summary>What to buy here: capped by stock and by what is already held.</summary>
    public int UnitsToBuy => _demand.UnitsToBuy;

    /// <summary>Still to be sourced somewhere, hold deducted.</summary>
    public int Outstanding => _demand.Outstanding;

    public int TotalRemaining => _demand.TotalRemaining;

    public int InHold => _demand.InHold;

    public bool HasInHold => _demand.InHold > 0;

    public int StationStock => _demand.StationStock;

    public int BuyPrice => _demand.BuyPrice;

    public bool IsSoldHere => _demand.IsSoldHere;

    public bool IsAvailableNow => _demand.UnitsToBuy > 0;

    public long EstimatedCost => (long)UnitsToBuy * BuyPrice;

    /// <summary>True when the station cannot cover everything the colonies need.</summary>
    public bool IsPartiallyCovered => IsSoldHere && StationStock < Outstanding;

    /// <summary>Colonies this is for, with the amount each still needs.</summary>
    public string ColoniesLabel => string.Join(
        "  -  ",
        _demand.Colonies.Select(share => $"{share.Project.DisplayName} {share.RemainingAmount:N0}"));

    public int ColonyCount => _demand.Colonies.Count;

    /// <summary>Fallback reference for a supply search when the ship system is unknown.</summary>
    public string? PrimaryColonySystem => _demand.Colonies
        .OrderByDescending(share => share.RemainingAmount)
        .Select(share => share.Project.StarSystem)
        .FirstOrDefault(system => !string.IsNullOrWhiteSpace(system));

    /// <summary>Single-line form used by the overlay.</summary>
    public string OverlayLine => $"{DisplayName}  x{UnitsToBuy:N0}   {ColoniesLabel}";
}
