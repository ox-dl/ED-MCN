using System;
using ED_MCN.Models;

namespace ED_MCN.Services.Market;

/// <summary>Watches Market.json. Events are raised on a background thread.</summary>
public interface IMarketService
{
    /// <summary>Last market read, or null when none has been read yet.</summary>
    MarketSnapshot? Current { get; }

    event EventHandler<MarketSnapshot>? MarketUpdated;

    void Start();

    void Stop();
}
