using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using ED_MCN.Models;
using ED_MCN.Services.Commodities;
using ED_MCN.Services.Game;
using ED_MCN.Services.Market.Dto;

namespace ED_MCN.Services.Market;

/// <summary>Reads Market.json on each rewrite; retries while the game still holds the file.</summary>
public sealed class MarketService : IMarketService, IDisposable
{
    private static readonly TimeSpan DebounceDelay = TimeSpan.FromMilliseconds(250);
    private const int ReadAttempts = 4;
    private const int ReadRetryDelayMs = 120;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    private readonly IGameFileLocator _locator;
    private readonly ICommodityNameResolver _resolver;
    private readonly object _gate = new();

    private FileSystemWatcher? _watcher;
    private Timer? _debounce;

    public MarketService(IGameFileLocator locator, ICommodityNameResolver resolver)
    {
        _locator = locator;
        _resolver = resolver;
    }

    public MarketSnapshot? Current { get; private set; }

    public event EventHandler<MarketSnapshot>? MarketUpdated;

    public void Start()
    {
        if (_watcher is not null) return;
        if (!_locator.DirectoryExists) return;

        // May be left over from an earlier session: load it, but do not report it as live.
        Reload(raiseEvent: false);

        _watcher = new FileSystemWatcher(_locator.JournalDirectory, "Market.json")
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
            EnableRaisingEvents = true,
        };

        _watcher.Changed += OnFileTouched;
        _watcher.Created += OnFileTouched;
    }

    public void Stop()
    {
        if (_watcher is not null)
        {
            _watcher.Changed -= OnFileTouched;
            _watcher.Created -= OnFileTouched;
            _watcher.Dispose();
            _watcher = null;
        }

        _debounce?.Dispose();
        _debounce = null;
    }

    public void Dispose() => Stop();

    /// <summary>A single save raises several Changed events; collapse them.</summary>
    private void OnFileTouched(object sender, FileSystemEventArgs e)
    {
        lock (_gate)
        {
            _debounce?.Dispose();
            _debounce = new Timer(_ => Reload(raiseEvent: true), null, DebounceDelay, Timeout.InfiniteTimeSpan);
        }
    }

    private void Reload(bool raiseEvent)
    {
        var snapshot = TryRead();
        if (snapshot is null) return;

        Current = snapshot;
        if (raiseEvent) MarketUpdated?.Invoke(this, snapshot);
    }

    private MarketSnapshot? TryRead()
    {
        for (var attempt = 0; attempt < ReadAttempts; attempt++)
        {
            try
            {
                return Read();
            }
            catch (IOException)
            {
                Thread.Sleep(ReadRetryDelayMs);
            }
            catch (UnauthorizedAccessException)
            {
                Thread.Sleep(ReadRetryDelayMs);
            }
            catch (JsonException)
            {
                // Truncated mid-write: wait for the complete file.
                Thread.Sleep(ReadRetryDelayMs);
            }
        }

        return null;
    }

    private MarketSnapshot? Read()
    {
        var path = _locator.MarketFilePath;
        if (!File.Exists(path)) return null;

        // Market.json carries a UTF-8 BOM that Utf8JsonReader rejects; ReadAllText strips it.
        var json = File.ReadAllText(path);
        var dto = JsonSerializer.Deserialize<MarketFileDto>(json, JsonOptions);
        if (dto is null) return null;

        var items = new Dictionary<CommodityId, MarketCommodity>(dto.Items.Count);
        foreach (var item in dto.Items)
        {
            var commodity = _resolver.Resolve(item.Name, item.NameLocalised);
            if (commodity.IsEmpty) continue;

            items[commodity] = new MarketCommodity(
                commodity,
                _resolver.GetDisplayName(commodity),
                item.BuyPrice,
                item.Stock,
                item.Demand);
        }

        return new MarketSnapshot
        {
            MarketId = dto.MarketId,
            StationName = dto.StationName ?? string.Empty,
            StarSystem = dto.StarSystem ?? string.Empty,
            Timestamp = dto.Timestamp,
            Items = items,
        };
    }
}
