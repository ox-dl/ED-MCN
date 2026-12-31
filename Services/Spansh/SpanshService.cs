using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ED_MCN.Models;

namespace ED_MCN.Services.Spansh;

/// <inheritdoc cref="ISpanshService"/>
public sealed class SpanshService : ISpanshService
{
    private const string SearchUrl = "https://spansh.co.uk/api/stations/search";

    private const string FleetCarrierType = "Drake-Class Carrier";

    /// <summary>
    /// Every Spansh station type that can sell goods, carriers excepted. Spansh has to be told what
    /// to keep, so a station type added by a game update must be added here
    /// (list: https://spansh.co.uk/api/stations/field_values/type).
    /// </summary>
    private static readonly string[] StationTypes =
    {
        "Asteroid base", "Coriolis Starport", "Dockable Planet Station", "Dodec Starport", "Mega ship",
        "Ocellus Starport", "Orbis Starport", "Outpost", "Planetary Outpost", "Planetary Port",
        "Settlement", "Surface Settlement",
    };

    /// <summary>More results than shown: unusable entries are filtered out after the call.</summary>
    private const int RequestedResults = 25;
    private const int ReturnedResults = 8;

    private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(10);

    private readonly HttpClient _http;
    private readonly ISpanshCommodityNames _names;

    private readonly ConcurrentDictionary<string, (DateTime FetchedAt, IReadOnlyList<SupplySource> Sources)> _cache
        = new(StringComparer.Ordinal);

    public SpanshService(HttpClient http, ISpanshCommodityNames names)
    {
        _http = http;
        _names = names;
    }

    public async Task<IReadOnlyList<SupplySource>> FindSuppliersAsync(
        CommodityId commodity,
        string referenceSystem,
        int minimumSupply,
        bool includeFleetCarriers,
        int maximumAgeDays,
        CancellationToken cancellationToken)
    {
        if (commodity.IsEmpty || string.IsNullOrWhiteSpace(referenceSystem))
        {
            return Array.Empty<SupplySource>();
        }

        var spanshName = await _names.GetSpanshNameAsync(commodity, cancellationToken).ConfigureAwait(false);
        if (spanshName is null) return Array.Empty<SupplySource>();

        var cacheKey = $"{spanshName}|{referenceSystem}|{minimumSupply}|{includeFleetCarriers}|{maximumAgeDays}";
        if (_cache.TryGetValue(cacheKey, out var cached)
            && DateTime.UtcNow - cached.FetchedAt < CacheLifetime)
        {
            return cached.Sources;
        }

        var sources = await SearchAsync(
                spanshName, referenceSystem, minimumSupply, includeFleetCarriers, maximumAgeDays, cancellationToken)
            .ConfigureAwait(false);

        // Cancelled or failed: caching it would show an empty list for as long as the cache lives.
        if (sources is null) return Array.Empty<SupplySource>();

        _cache[cacheKey] = (DateTime.UtcNow, sources);
        return sources;
    }

    /// <summary>Null when the search did not complete, which is not the same as finding nothing.</summary>
    private async Task<IReadOnlyList<SupplySource>?> SearchAsync(
        string spanshName,
        string referenceSystem,
        int minimumSupply,
        bool includeFleetCarriers,
        int maximumAgeDays,
        CancellationToken cancellationToken)
    {
        var filters = new Dictionary<string, object>
        {
            ["market"] = new[]
            {
                new
                {
                    name = spanshName,
                    // Without the comparison, Spansh does not read the two values as a range and
                    // silently drops nearly every station.
                    supply = new
                    {
                        value = new[] { Math.Max(1, minimumSupply).ToString(), "10000000" },
                        comparison = "<=>",
                    },
                },
            },
        };

        // Filtered by Spansh, not after the call: old reports would fill the page instead.
        // The upper bound is a day ahead so a clock running late does not hide fresh reports.
        var now = DateTime.UtcNow;
        filters["market_updated_at"] = new
        {
            value = new[] { now.AddDays(-maximumAgeDays), now.AddDays(1) },
            comparison = "<=>",
        };

        // A carrier can move or stop selling at any moment; off by default.
        if (!includeFleetCarriers) filters["type"] = new { value = StationTypes };

        var request = new
        {
            filters,
            sort = new[] { new { distance = new { direction = "asc" } } },
            size = RequestedResults,
            page = 0,
            reference_system = referenceSystem,
        };

        try
        {
            using var response = await _http.PostAsJsonAsync(SearchUrl, request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return null;

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            return Parse(document, spanshName, minimumSupply);
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Each result embeds the whole station market, so the line is picked out by hand.</summary>
    private static List<SupplySource> Parse(
        JsonDocument document,
        string spanshName,
        int minimumSupply)
    {
        var sources = new List<SupplySource>();

        if (!document.RootElement.TryGetProperty("results", out var results)) return sources;

        foreach (var result in results.EnumerateArray())
        {
            if (!result.TryGetProperty("market", out var market)) continue;

            var supply = 0;
            var buyPrice = 0;
            foreach (var entry in market.EnumerateArray())
            {
                if (!entry.TryGetProperty("commodity", out var name)) continue;
                if (!string.Equals(name.GetString(), spanshName, StringComparison.Ordinal)) continue;

                supply = entry.TryGetProperty("supply", out var s) ? s.GetInt32() : 0;
                buyPrice = entry.TryGetProperty("buy_price", out var p) ? p.GetInt32() : 0;
                break;
            }

            // A station listing the commodity at price 0 does not actually sell it.
            if (supply < minimumSupply || buyPrice <= 0) continue;

            sources.Add(new SupplySource
            {
                StationName = GetString(result, "name") ?? "?",
                SystemName = GetString(result, "system_name") ?? "?",
                DistanceLy = GetDouble(result, "distance"),
                DistanceToArrivalLs = GetDouble(result, "distance_to_arrival"),
                Supply = supply,
                BuyPrice = buyPrice,
                HasLargePad = result.TryGetProperty("has_large_pad", out var pad)
                              && pad.ValueKind == JsonValueKind.True,
                // Not carrier_name: Spansh leaves it out for some carriers.
                IsFleetCarrier = GetString(result, "type") == FleetCarrierType,
                UpdatedAt = GetDate(result, "market_updated_at") ?? GetDate(result, "updated_at"),
            });
        }

        return sources
            .OrderBy(source => source.DistanceLy)
            .Take(ReturnedResults)
            .ToList();
    }

    private static string? GetString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static double GetDouble(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetDouble()
            : 0d;

    private static DateTime? GetDate(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value)
        && value.ValueKind == JsonValueKind.String
        && DateTime.TryParse(value.GetString(), null, System.Globalization.DateTimeStyles.AdjustToUniversal, out var parsed)
            ? parsed
            : null;
}
