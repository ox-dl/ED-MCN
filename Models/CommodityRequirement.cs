using System;

namespace ED_MCN.Models;

public sealed record CommodityRequirement(
    CommodityId Commodity,
    string DisplayName,
    int RequiredAmount,
    int ProvidedAmount,
    int Payment)
{
    public int RemainingAmount => Math.Max(0, RequiredAmount - ProvidedAmount);

    public bool IsSatisfied => RemainingAmount == 0;
}
