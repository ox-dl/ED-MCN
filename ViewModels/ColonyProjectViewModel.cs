using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using ED_MCN.Models;

namespace ED_MCN.ViewModels;

/// <summary>One colony in the main window. Updated in place to keep selection and scroll.</summary>
public sealed partial class ColonyProjectViewModel : ObservableObject
{
    [ObservableProperty] private string _displayName = string.Empty;
    [ObservableProperty] private string _starSystem = string.Empty;
    [ObservableProperty] private string? _siteType;
    [ObservableProperty] private double _constructionProgress;
    [ObservableProperty] private bool _isComplete;
    [ObservableProperty] private bool _isFailed;
    [ObservableProperty] private int _remainingUnits;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAvailableHere), nameof(AvailableHereLabel))]
    private int _availableHereCount;

    [ObservableProperty] private bool _isSelected;

    public ColonyProjectViewModel(ColonyProject project, MarketSnapshot? market)
    {
        MarketId = project.MarketId;
        Update(project, market);
    }

    public long MarketId { get; }

    public ObservableCollection<CommodityRequirementViewModel> Requirements { get; } = new();

    public double ProgressPercent => ConstructionProgress * 100d;

    public bool HasAvailableHere => AvailableHereCount > 0;

    public string AvailableHereLabel => AvailableHereCount == 1 ? "commodity on sale here" : "commodities on sale here";

    public void Update(ColonyProject project, MarketSnapshot? market)
    {
        DisplayName = project.DisplayName;
        StarSystem = project.StarSystem ?? string.Empty;
        SiteType = project.SiteType;
        ConstructionProgress = project.ConstructionProgress;
        IsComplete = project.ConstructionComplete;
        IsFailed = project.ConstructionFailed;
        OnPropertyChanged(nameof(ProgressPercent));

        var requirements = BuildRequirements(project, market);

        Requirements.Clear();
        foreach (var requirement in requirements) Requirements.Add(requirement);

        RemainingUnits = project.ResourcesRequired.Sum(r => r.RemainingAmount);
        AvailableHereCount = requirements.Count(r => r.IsAvailableHere && !r.IsSatisfied);
    }

    private static List<CommodityRequirementViewModel> BuildRequirements(ColonyProject project, MarketSnapshot? market)
    {
        return project.ResourcesRequired
            .OrderByDescending(r => r.RemainingAmount)
            .Select(r => new CommodityRequirementViewModel(
                r,
                market is not null
                    && market.Items.TryGetValue(r.Commodity, out var offer)
                    && offer.IsPurchasable))
            .ToList();
    }
}
