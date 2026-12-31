namespace ED_MCN.Models;

public sealed record MarketCommodity(
    CommodityId Commodity,
    string DisplayName,
    int BuyPrice,
    int Stock,
    int Demand)
{
    public bool IsPurchasable => Stock > 0;
}
