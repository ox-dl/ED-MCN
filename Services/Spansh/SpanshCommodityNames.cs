using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ED_MCN.Models;

namespace ED_MCN.Services.Spansh;

public sealed class SpanshCommodityNames : ISpanshCommodityNames
{
    private const string FieldValuesUrl = "https://spansh.co.uk/api/stations/field_values/market";

    /// <summary>Symbols whose Spansh name cannot be derived by stripping punctuation.</summary>
    private static readonly Dictionary<string, string> Overrides = new(StringComparer.Ordinal)
    {
        ["hazardousenvironmentsuits"] = "H.E. Suits",
        ["terrainenrichmentsystems"] = "Land Enrichment Systems",
        ["agriculturalmedicines"] = "Agri-Medicines",
        ["atmosphericextractors"] = "Atmospheric Processors",
        ["comercialsamples"] = "Commercial Samples",
        ["coolinghoses"] = "Micro-weave Cooling Hoses",
        ["diagnosticsensor"] = "Hardware Diagnostic Sensor",
        ["encripteddatastorage"] = "Encrypted Data Storage",
        ["heliostaticfurnaces"] = "Microbial Furnaces",
        ["largeexplorationdatacash"] = "Large Survey Data Cache",
        ["lowtemperaturediamond"] = "Low Temperature Diamonds",
        ["marinesupplies"] = "Marine Equipment",
        ["mutomimager"] = "Muon Imager",
        ["opal"] = "Void Opal",
        ["platinumaloy"] = "Platinum Alloy",
        ["powergridassembly"] = "Energy Grid Assembly",
        ["powertransferconduits"] = "Power Transfer Bus",
        ["skimercomponents"] = "Skimmer Components",
        ["smallexplorationdatacash"] = "Small Survey Data Cache",
        ["unocuppiedescapepod"] = "Unoccupied Escape Pod",
        ["usscargorareartwork"] = "Rare Artwork",
    };

    private readonly HttpClient _http;
    private readonly SemaphoreSlim _loadGate = new(1, 1);

    private Dictionary<string, string>? _byNormalisedName;

    public SpanshCommodityNames(HttpClient http) => _http = http;

    public bool IsLoaded => _byNormalisedName is not null;

    /// <summary>A failure is retried by the first search.</summary>
    public Task PreloadAsync() => LoadNamesAsync(CancellationToken.None);

    public async Task<string?> GetSpanshNameAsync(CommodityId commodity, CancellationToken cancellationToken)
    {
        if (commodity.IsEmpty) return null;
        if (Overrides.TryGetValue(commodity.Value, out var known)) return known;

        var names = await LoadNamesAsync(cancellationToken).ConfigureAwait(false);
        return names is not null && names.TryGetValue(commodity.Value, out var match) ? match : null;
    }

    /// <summary>Fetched once per session; the commodity list only changes on a game update.</summary>
    private async Task<Dictionary<string, string>?> LoadNamesAsync(CancellationToken cancellationToken)
    {
        if (_byNormalisedName is not null) return _byNormalisedName;

        await _loadGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_byNormalisedName is not null) return _byNormalisedName;

            using var response = await _http.GetAsync(FieldValuesUrl, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return null;

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            if (!document.RootElement.TryGetProperty("min_max", out var minMax)) return null;

            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var property in minMax.EnumerateObject())
            {
                map[Normalise(property.Name)] = property.Name;
            }

            _byNormalisedName = map;
            return map;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
        finally
        {
            _loadGate.Release();
        }
    }

    /// <summary>"CMM Composite" and "Micro-weave Cooling Hoses" to the game's symbol spelling.</summary>
    private static string Normalise(string spanshName)
    {
        var builder = new StringBuilder(spanshName.Length);
        foreach (var character in spanshName)
        {
            if (char.IsLetterOrDigit(character)) builder.Append(char.ToLowerInvariant(character));
        }

        return builder.ToString();
    }
}
