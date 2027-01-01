using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using ED_MCN.Models;
using ED_MCN.Services.Commodities;
using ED_MCN.Services.Game;
using ED_MCN.Services.Journal.Dto;

namespace ED_MCN.Services.Journal;

/// <summary>Tails Journal.*.log by polling: FileSystemWatcher misses appends to the open file.</summary>
public sealed class JournalService : IJournalService, IDisposable
{
    private const int ReplayFileCount = 8;

    /// <summary>Older files are only searched for unfinished sites not visited lately.</summary>
    private static readonly TimeSpan SiteHistory = TimeSpan.FromDays(60);

    private static readonly Regex MarketIdPattern = new("\"MarketID\":(\\d+)", RegexOptions.Compiled);

    private const char LineSeparator = '\n';
    private const string SitePrefixEnd = "Construction Site:";
    private const string ColonisationShipPrefix = "$EXT_PANEL_ColonisationShip";

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    private readonly IGameFileLocator _locator;
    private readonly ICommodityNameResolver _resolver;
    private readonly object _gate = new();

    private Timer? _timer;

    /// <summary>True during the startup replay: old MarketBuy events must not invent cargo.</summary>
    private bool _isReplaying;

    private string? _currentFile;
    private long _position;
    private string _pendingLine = string.Empty;

    public JournalService(IGameFileLocator locator, ICommodityNameResolver resolver)
    {
        _locator = locator;
        _resolver = resolver;
    }

    public event EventHandler<ColonyProjectUpdatedEventArgs>? ProjectUpdated;
    public event EventHandler<StationIdentifiedEventArgs>? StationIdentified;
    public event EventHandler<CommodityPurchasedEventArgs>? CommodityPurchased;
    public event EventHandler<LocationChangedEventArgs>? LocationChanged;
    public event EventHandler<CargoCapacityChangedEventArgs>? CargoCapacityChanged;

    public void Start()
    {
        if (_timer is not null) return;
        if (!_locator.DirectoryExists) return;

        ReplayRecentFiles();
        _timer = new Timer(_ => SafePoll(), null, PollInterval, PollInterval);
    }

    public void Stop()
    {
        _timer?.Dispose();
        _timer = null;
    }

    public void Dispose() => Stop();

    private void ReplayRecentFiles()
    {
        var files = EnumerateJournalFiles();
        if (files.Count == 0) return;

        _isReplaying = true;
        try
        {
            RecoverOlderSites(files.SkipLast(ReplayFileCount));

            foreach (var file in files.TakeLast(ReplayFileCount))
            {
                _currentFile = file;
                _position = 0;
                _pendingLine = string.Empty;
                ReadAppendedLines();
            }
        }
        finally
        {
            _isReplaying = false;
        }
    }

    /// <summary>Raises the last known state of each unfinished site, not its whole history.</summary>
    private void RecoverOlderSites(IEnumerable<string> files)
    {
        var oldest = DateTime.UtcNow - SiteHistory;
        var sites = new Dictionary<string, string>(StringComparer.Ordinal);
        var stations = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var file in files.Where(file => File.GetLastWriteTimeUtc(file) >= oldest))
        {
            try
            {
                foreach (var line in File.ReadLines(file))
                {
                    // Plain text search: parsing every line of two months would slow the startup.
                    Dictionary<string, string> target;
                    if (HasEvent(line, "ColonisationConstructionDepot")) target = sites;
                    else if (HasEvent(line, "Docked") || HasEvent(line, "Location")
                             || HasEvent(line, "CarrierJump")) target = stations;
                    else continue;

                    var marketId = MarketIdPattern.Match(line);
                    if (marketId.Success) target[marketId.Groups[1].Value] = line;
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // One unreadable old file must not prevent the app from starting.
            }
        }

        foreach (var line in stations.Values) RaiseStationIdentified(line);
        foreach (var line in sites.Values) RaiseProjectUpdated(line, onlyActive: true);
    }

    private static bool HasEvent(string line, string eventName) =>
        line.Contains($"\"event\":\"{eventName}\"", StringComparison.Ordinal);

    private void SafePoll()
    {
        try
        {
            Poll();
        }
        catch (IOException)
        {
            // The game is mid-write; the next tick resumes from the same position.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private void Poll()
    {
        lock (_gate)
        {
            var newest = EnumerateJournalFiles().LastOrDefault();
            if (newest is null) return;

            if (!string.Equals(newest, _currentFile, StringComparison.OrdinalIgnoreCase))
            {
                _currentFile = newest;
                _position = 0;
                _pendingLine = string.Empty;
            }

            ReadAppendedLines();
        }
    }

    private List<string> EnumerateJournalFiles()
    {
        if (!_locator.DirectoryExists) return new List<string>();

        // The ISO timestamp in the file name makes ordinal sorting chronological.
        return Directory.GetFiles(_locator.JournalDirectory, "Journal.*.log")
            .OrderBy(Path.GetFileName, StringComparer.Ordinal)
            .ToList();
    }

    private void ReadAppendedLines()
    {
        if (_currentFile is null) return;

        using var stream = new FileStream(
            _currentFile, FileMode.Open, FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);

        if (stream.Length < _position)
        {
            _position = 0;
            _pendingLine = string.Empty;
        }

        var remaining = stream.Length - _position;
        if (remaining <= 0) return;

        stream.Seek(_position, SeekOrigin.Begin);
        var buffer = new byte[remaining];
        var read = stream.Read(buffer, 0, buffer.Length);
        _position += read;

        var text = _pendingLine + Encoding.UTF8.GetString(buffer, 0, read);
        var lines = text.Split(LineSeparator);

        // A trailing fragment means the game has not finished writing that line yet.
        var complete = text.EndsWith(LineSeparator);
        _pendingLine = complete ? string.Empty : lines[^1];
        var completeCount = complete ? lines.Length : lines.Length - 1;

        for (var i = 0; i < completeCount; i++)
        {
            var line = lines[i].Trim();
            if (line.Length > 0) ProcessLine(line);
        }
    }

    private void ProcessLine(string line)
    {
        string eventName;
        try
        {
            eventName = JsonSerializer.Deserialize<JournalHeaderDto>(line, JsonOptions)?.Event ?? string.Empty;
        }
        catch (JsonException)
        {
            return;
        }

        switch (eventName)
        {
            case "ColonisationConstructionDepot":
                RaiseProjectUpdated(line);
                break;

            case "Docked":
            case "Location":
            case "CarrierJump":
                RaiseStationIdentified(line);
                RaiseLocationChanged(line, eventName);
                break;

            case "Undocked":
            case "FSDJump":
            case "SupercruiseEntry":
                RaiseLocationChanged(line, eventName);
                break;

            case "MarketBuy":
                RaiseCommodityPurchased(line);
                break;

            case "Loadout":
                RaiseCargoCapacityChanged(line);
                break;
        }
    }

    private void RaiseProjectUpdated(string line, bool onlyActive = false)
    {
        ConstructionDepotDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<ConstructionDepotDto>(line, JsonOptions);
        }
        catch (JsonException)
        {
            return;
        }

        if (dto is null) return;
        if (onlyActive && (dto.ConstructionComplete || dto.ConstructionFailed)) return;

        var requirements = new List<CommodityRequirement>(dto.ResourcesRequired.Count);
        foreach (var resource in dto.ResourcesRequired)
        {
            var commodity = _resolver.Resolve(resource.Name, resource.NameLocalised);
            if (commodity.IsEmpty) continue;

            requirements.Add(new CommodityRequirement(
                commodity,
                _resolver.GetDisplayName(commodity),
                resource.RequiredAmount,
                resource.ProvidedAmount,
                resource.Payment));
        }

        var project = new ColonyProject
        {
            MarketId = dto.MarketId,
            LastUpdated = dto.Timestamp,
            ConstructionProgress = dto.ConstructionProgress,
            ConstructionComplete = dto.ConstructionComplete,
            ConstructionFailed = dto.ConstructionFailed,
            ResourcesRequired = requirements,
        };

        ProjectUpdated?.Invoke(this, new ColonyProjectUpdatedEventArgs(project));
    }

    private void RaiseStationIdentified(string line)
    {
        StationIdentityDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<StationIdentityDto>(line, JsonOptions);
        }
        catch (JsonException)
        {
            return;
        }

        if (dto?.MarketId is not { } marketId) return;

        StationIdentified?.Invoke(this, new StationIdentifiedEventArgs(
            marketId, CleanStationName(dto.StationName), dto.StarSystem, GetSiteType(dto)));
    }

    private void RaiseCommodityPurchased(string line)
    {
        // Only live purchases change the hold; Cargo.json covers everything before startup.
        if (_isReplaying) return;

        MarketBuyDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<MarketBuyDto>(line, JsonOptions);
        }
        catch (JsonException)
        {
            return;
        }

        if (dto is null || dto.Count <= 0) return;

        var commodity = _resolver.Resolve(dto.Type, dto.TypeLocalised);
        if (commodity.IsEmpty) return;

        CommodityPurchased?.Invoke(this, new CommodityPurchasedEventArgs(dto.MarketId, commodity, dto.Count));
    }

    private void RaiseCargoCapacityChanged(string line)
    {
        LoadoutDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<LoadoutDto>(line, JsonOptions);
        }
        catch (JsonException)
        {
            return;
        }

        if (dto?.CargoCapacity is not { } capacity) return;

        CargoCapacityChanged?.Invoke(this, new CargoCapacityChangedEventArgs(capacity));
    }

    private void RaiseLocationChanged(string line, string eventName)
    {
        LocationDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<LocationDto>(line, JsonOptions);
        }
        catch (JsonException)
        {
            return;
        }

        if (dto is null) return;

        var isDocked = eventName switch
        {
            "Docked" => true,
            "CarrierJump" => true,
            "Location" => dto.Docked ?? false,
            _ => false,
        };

        LocationChanged?.Invoke(this, new LocationChangedEventArgs(isDocked, dto.MarketId, dto.StarSystem));
    }

    /// <summary>
    /// What the site is, in the words of Spansh. The journal never tells what is being built there.
    /// </summary>
    private static string? GetSiteType(StationIdentityDto dto)
    {
        // Its StationType is a misleading "SurfaceStation".
        if (dto.StationName?.StartsWith(ColonisationShipPrefix, StringComparison.OrdinalIgnoreCase) == true)
            return "Colonisation Ship";

        return dto.StationType switch
        {
            "PlanetaryConstructionDepot" => "Planetary Construction Depot",
            "SpaceConstructionDepot" => "Space Construction Depot",
            _ => null,
        };
    }

    /// <summary>
    /// Site names come prefixed: "$EXT_PANEL_ColonisationShip; Battuta Expedition" or
    /// "Planetary Construction Site: Saito Horizon".
    /// </summary>
    private static string? CleanStationName(string? stationName)
    {
        if (string.IsNullOrWhiteSpace(stationName)) return null;

        var name = stationName.Trim();
        var marker = name.IndexOf(';');
        if (name.StartsWith('$') && marker >= 0) name = name[(marker + 1)..].Trim();

        var site = name.IndexOf(SitePrefixEnd, StringComparison.OrdinalIgnoreCase);
        if (site >= 0) name = name[(site + SitePrefixEnd.Length)..].Trim();

        return name.Length == 0 ? null : name;
    }
}
