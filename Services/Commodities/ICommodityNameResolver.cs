using ED_MCN.Models;

namespace ED_MCN.Services.Commodities;

/// <summary>Normalises journal commodity symbols and keeps the best display name for each.</summary>
public interface ICommodityNameResolver
{
    /// <summary>Normalises a journal symbol. Returns an empty id for null/blank input.</summary>
    CommodityId Resolve(string? journalSymbol);

    /// <summary>Normalises and records the localised label the game provided alongside it.</summary>
    CommodityId Resolve(string? journalSymbol, string? localisedName);

    /// <summary>Best known label: the game's localised name when seen, a prettified symbol otherwise.</summary>
    string GetDisplayName(CommodityId commodity);
}
