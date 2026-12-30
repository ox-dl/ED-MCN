using System;

namespace ED_MCN.Models;

/// <summary>One commodity a site still needs. Immutable: the journal republishes the whole list.</summary>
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
