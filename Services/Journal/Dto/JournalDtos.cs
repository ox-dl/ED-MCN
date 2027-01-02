using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ED_MCN.Services.Journal.Dto;

internal sealed class JournalHeaderDto
{
    [JsonPropertyName("timestamp")] public DateTime Timestamp { get; set; }
    [JsonPropertyName("event")] public string Event { get; set; } = string.Empty;
}

internal sealed class ConstructionDepotDto
{
    [JsonPropertyName("timestamp")] public DateTime Timestamp { get; set; }
    [JsonPropertyName("MarketID")] public long MarketId { get; set; }
    public double ConstructionProgress { get; set; }
    public bool ConstructionComplete { get; set; }
    public bool ConstructionFailed { get; set; }
    public List<ResourceRequiredDto> ResourcesRequired { get; set; } = new();
}

internal sealed class ResourceRequiredDto
{
    public string? Name { get; set; }
    [JsonPropertyName("Name_Localised")] public string? NameLocalised { get; set; }
    public int RequiredAmount { get; set; }
    public int ProvidedAmount { get; set; }
    public int Payment { get; set; }
}

/// <summary>Docked / Location / CarrierJump: the only place a MarketID gets a readable name.</summary>
internal sealed class StationIdentityDto
{
    [JsonPropertyName("MarketID")] public long? MarketId { get; set; }
    public string? StationName { get; set; }
    public string? StationType { get; set; }
    public string? StarSystem { get; set; }
}

/// <summary>Written at login and after every ship swap or outfitting change.</summary>
internal sealed class LoadoutDto
{
    public int? CargoCapacity { get; set; }
    public double UnladenMass { get; set; }
    public FuelCapacityDto? FuelCapacity { get; set; }
    public List<ModuleDto> Modules { get; set; } = new();
}

internal sealed class FuelCapacityDto
{
    public double Main { get; set; }
}

internal sealed class ModuleDto
{
    public string Slot { get; set; } = string.Empty;
    public string Item { get; set; } = string.Empty;
    public bool On { get; set; }
    public EngineeringDto? Engineering { get; set; }
}

internal sealed class EngineeringDto
{
    public List<ModifierDto> Modifiers { get; set; } = new();
}

internal sealed class ModifierDto
{
    public string Label { get; set; } = string.Empty;

    /// <summary>Null for the few modifiers described by a text.</summary>
    public double? Value { get; set; }
}

/// <summary>MarketBuy reports the commodity as a bare lowercase symbol, e.g. "powergenerators".</summary>
internal sealed class MarketBuyDto
{
    [JsonPropertyName("MarketID")] public long MarketId { get; set; }
    public string? Type { get; set; }
    [JsonPropertyName("Type_Localised")] public string? TypeLocalised { get; set; }
    public int Count { get; set; }
}

internal sealed class LocationDto
{
    [JsonPropertyName("MarketID")] public long? MarketId { get; set; }
    public string? StarSystem { get; set; }

    /// <summary>Only present on the Location event.</summary>
    public bool? Docked { get; set; }
}
