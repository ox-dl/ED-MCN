using System;

namespace ED_MCN.Models;

/// <summary>Normalised commodity key, e.g. "cmmcomposite". Never a localised name.</summary>
public readonly record struct CommodityId
{
    private readonly string? _value;

    public CommodityId(string normalisedValue) => _value = normalisedValue;

    public string Value => _value ?? string.Empty;

    public bool IsEmpty => string.IsNullOrEmpty(_value);

    public override string ToString() => Value;
}
