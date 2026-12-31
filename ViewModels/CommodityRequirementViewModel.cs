using ED_MCN.Models;

namespace ED_MCN.ViewModels;

public sealed class CommodityRequirementViewModel
{
    private readonly CommodityRequirement _requirement;

    public CommodityRequirementViewModel(CommodityRequirement requirement, bool isAvailableHere)
    {
        _requirement = requirement;
        IsAvailableHere = isAvailableHere;
    }

    public string DisplayName => _requirement.DisplayName;

    public int RequiredAmount => _requirement.RequiredAmount;

    public int ProvidedAmount => _requirement.ProvidedAmount;

    public int RemainingAmount => _requirement.RemainingAmount;

    public bool IsSatisfied => _requirement.IsSatisfied;

    public bool IsAvailableHere { get; }

    public double CompletionRatio => RequiredAmount == 0
        ? 1d
        : (double)ProvidedAmount / RequiredAmount;
}
