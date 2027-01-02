using System.Threading;
using System.Threading.Tasks;
using ED_MCN.Models;

namespace ED_MCN.Services.Spansh;

/// <summary>Maps a CommodityId to the English name Spansh indexes it under.</summary>
public interface ISpanshCommodityNames
{
    /// <summary>False as long as the list could not be fetched: a null name then proves nothing.</summary>
    bool IsLoaded { get; }

    Task<string?> GetSpanshNameAsync(CommodityId commodity, CancellationToken cancellationToken);
}
