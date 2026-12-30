using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ED_MCN.Services.Market.Dto;

/// <summary>Raw Market.json payload. Service layer only - see ED_MCN.Models for the domain shape.</summary>
internal sealed class MarketFileDto
{
    [JsonPropertyName("timestamp")] public DateTime Timestamp { get; set; }
    [JsonPropertyName("MarketID")] public long MarketId { get; set; }
    public string? StationName { get; set; }
    public string? StarSystem { get; set; }
    public List<MarketItemDto> Items { get; set; } = new();
}

internal sealed class MarketItemDto
{
    public string? Name { get; set; }
    [JsonPropertyName("Name_Localised")] public string? NameLocalised { get; set; }
    public int BuyPrice { get; set; }
    public int Stock { get; set; }
    public int Demand { get; set; }
}
