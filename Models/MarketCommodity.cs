namespace ED_MCN.Models;

/// <summary>One tradable commodity in the currently docked station's market.</summary>
public sealed record MarketCommodity(
    CommodityId Commodity,
    string DisplayName,
    int BuyPrice,
    int Stock,
    int Demand)
{
    /// <summary>True when the station actually sells units right now.</summary>
    public bool IsPurchasable => Stock > 0;
}
