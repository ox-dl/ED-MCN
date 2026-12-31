using ED_MCN.Models;

namespace ED_MCN.Services.Commodities;

/// <summary>Normalises journal commodity symbols and keeps the best display name for each.</summary>
public interface ICommodityNameResolver
{
    CommodityId Resolve(string? journalSymbol);

    CommodityId Resolve(string? journalSymbol, string? localisedName);

    string GetDisplayName(CommodityId commodity);
}
