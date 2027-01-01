using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using ED_MCN.Models;
using ED_MCN.Services.Commodities;
using ED_MCN.Services.Game;

namespace ED_MCN.Services.Cargo;

public sealed class CargoService : ICargoService, IDisposable
{
    private static readonly TimeSpan DebounceDelay = TimeSpan.FromMilliseconds(150);
    private const int ReadAttempts = 4;
    private const int ReadRetryDelayMs = 100;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    private readonly IGameFileLocator _locator;
    private readonly ICommodityNameResolver _resolver;
    private readonly object _gate = new();

    private Dictionary<CommodityId, int> _hold = new();
    private FileSystemWatcher? _watcher;
    private Timer? _debounce;

    public CargoService(IGameFileLocator locator, ICommodityNameResolver resolver)
    {
        _locator = locator;
        _resolver = resolver;
    }

    public IReadOnlyDictionary<CommodityId, int> Hold
    {
        get
        {
            lock (_gate) return new Dictionary<CommodityId, int>(_hold);
        }
    }

    public event EventHandler? CargoChanged;

    public void Start()
    {
        if (_watcher is not null) return;
        if (!_locator.DirectoryExists) return;

        Reload();

        _watcher = new FileSystemWatcher(_locator.JournalDirectory, "Cargo.json")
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

    public void ApplyPurchase(CommodityId commodity, int count)
    {
        if (commodity.IsEmpty || count <= 0) return;

        lock (_gate)
        {
            _hold.TryGetValue(commodity, out var held);
            _hold[commodity] = held + count;
        }

        CargoChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnFileTouched(object sender, FileSystemEventArgs e)
    {
        lock (_gate)
        {
            _debounce?.Dispose();
            _debounce = new Timer(_ => Reload(), null, DebounceDelay, Timeout.InfiniteTimeSpan);
        }
    }

    private void Reload()
    {
        var hold = TryRead();
        if (hold is null) return;

        lock (_gate) _hold = hold;

        CargoChanged?.Invoke(this, EventArgs.Empty);
    }

    private Dictionary<CommodityId, int>? TryRead()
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
                Thread.Sleep(ReadRetryDelayMs);
            }
        }

        return null;
    }

    private Dictionary<CommodityId, int>? Read()
    {
        var path = Path.Combine(_locator.JournalDirectory, "Cargo.json");
        if (!File.Exists(path)) return null;

        // Same UTF-8 BOM as Market.json.
        var dto = JsonSerializer.Deserialize<CargoFileDto>(File.ReadAllText(path), JsonOptions);
        if (dto is null) return null;

        // While driving an SRV, the file describes the SRV: keep the last known hold of the ship.
        if (dto.Vessel is not (null or "Ship")) return null;

        var hold = new Dictionary<CommodityId, int>();
        foreach (var item in dto.Inventory)
        {
            var commodity = _resolver.Resolve(item.Name, item.NameLocalised);
            if (commodity.IsEmpty) continue;

            hold.TryGetValue(commodity, out var held);
            hold[commodity] = held + item.Count;
        }

        return hold;
    }

    private sealed class CargoFileDto
    {
        public string? Vessel { get; set; }

        public List<CargoItemDto> Inventory { get; set; } = new();
    }

    private sealed class CargoItemDto
    {
        /// <summary>Bare lowercase symbol here, e.g. "powergenerators" - no $ wrapper.</summary>
        public string? Name { get; set; }

        [JsonPropertyName("Name_Localised")] public string? NameLocalised { get; set; }

        public int Count { get; set; }
    }
}
