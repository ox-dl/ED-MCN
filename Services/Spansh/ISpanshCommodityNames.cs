using System.Threading;
using System.Threading.Tasks;
using ED_MCN.Models;

namespace ED_MCN.Services.Spansh;

/// <summary>Maps a CommodityId to the English name Spansh indexes it under.</summary>
public interface ISpanshCommodityNames
{
    Task<string?> GetSpanshNameAsync(CommodityId commodity, CancellationToken cancellationToken);
}
