using System;
using ED_MCN.Models;

namespace ED_MCN.Services.Market;

/// <summary>Watches Market.json. Events are raised on a background thread.</summary>
public interface IMarketService
{
    MarketSnapshot? Current { get; }

    event EventHandler<MarketSnapshot>? MarketUpdated;

    void Start();

    void Stop();
}
