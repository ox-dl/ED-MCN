using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using ED_MCN.Models;

namespace ED_MCN.Services.Commodities;

/// <inheritdoc cref="ICommodityNameResolver"/>
public sealed class CommodityNameResolver : ICommodityNameResolver
{
    private const string NameSuffix = "_name";

    private readonly ConcurrentDictionary<string, string> _displayNames = new(StringComparer.Ordinal);

    public CommodityId Resolve(string? journalSymbol) => new(Normalise(journalSymbol));

    public CommodityId Resolve(string? journalSymbol, string? localisedName)
    {
        var id = new CommodityId(Normalise(journalSymbol));
        if (!id.IsEmpty && !string.IsNullOrWhiteSpace(localisedName))
        {
            _displayNames[id.Value] = localisedName!.Trim();
        }

        return id;
    }

    public string GetDisplayName(CommodityId commodity)
    {
        if (commodity.IsEmpty) return string.Empty;
        return _displayNames.TryGetValue(commodity.Value, out var name) ? name : Prettify(commodity.Value);
    }

    /// <summary>Strips the $..._name; wrapper and lowercases, e.g. to "ceramiccomposites".</summary>
    private static string Normalise(string? journalSymbol)
    {
        if (string.IsNullOrWhiteSpace(journalSymbol)) return string.Empty;

        var value = journalSymbol.Trim();
        if (value.StartsWith('$')) value = value[1..];
        if (value.EndsWith(';')) value = value[..^1];
        if (value.EndsWith(NameSuffix, StringComparison.OrdinalIgnoreCase)) value = value[..^NameSuffix.Length];

        return value.ToLowerInvariant();
    }

    /// <summary>Last-resort label when the game never gave us a localised name.</summary>
    private static string Prettify(string normalised)
    {
        if (normalised.Length == 0) return string.Empty;

        var builder = new StringBuilder(normalised.Length);
        builder.Append(char.ToUpper(normalised[0], CultureInfo.InvariantCulture));
        builder.Append(normalised.AsSpan(1));
        return builder.ToString();
    }
}
