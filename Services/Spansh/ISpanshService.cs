using System.Threading;
using System.Threading.Tasks;
using ED_MCN.Models;

namespace ED_MCN.Services.Spansh;

public interface ISpanshService
{
    /// <summary>Older market reports are ignored: the stock has usually changed since.</summary>
    const int DefaultMaximumAgeDays = 30;

    Task<SupplySearch> FindSuppliersAsync(
        CommodityId commodity,
        string referenceSystem,
        int minimumSupply,
        bool includeFleetCarriers,
        bool onlyLargePads,
        int maximumAgeDays,
        CancellationToken cancellationToken);
}
