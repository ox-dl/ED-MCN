using ED_MCN.Models;

namespace ED_MCN.ViewModels;

/// <summary>One requirement line of a colony. Immutable, replaced on update.</summary>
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

    /// <summary>True when the station the Commander is docked at sells this right now.</summary>
    public bool IsAvailableHere { get; }

    public double CompletionRatio => RequiredAmount == 0
        ? 1d
        : (double)ProvidedAmount / RequiredAmount;
}
