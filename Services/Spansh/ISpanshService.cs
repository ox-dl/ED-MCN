using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ED_MCN.Models;

namespace ED_MCN.Services.Spansh;

/// <summary>Finds where a commodity can be bought, via the public Spansh station search.</summary>
public interface ISpanshService
{
    /// <summary>Older market reports are ignored: the stock has usually changed since.</summary>
    const int DefaultMaximumAgeDays = 30;

    /// <summary>
    /// Stations selling the commodity, nearest first, with a market report recent enough to trust.
    /// Empty if unknown or unreachable.
    /// </summary>
    Task<IReadOnlyList<SupplySource>> FindSuppliersAsync(
        CommodityId commodity,
        string referenceSystem,
        int minimumSupply,
        bool includeFleetCarriers,
        int maximumAgeDays,
        CancellationToken cancellationToken);
}
