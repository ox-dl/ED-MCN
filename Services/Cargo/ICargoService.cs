using System;
using System.Collections.Generic;
using ED_MCN.Models;

namespace ED_MCN.Services.Cargo;

/// <summary>Watches Cargo.json, the truth about what the ship carries.</summary>
public interface ICargoService
{
    /// <summary>Units currently held, by commodity. Empty until the first read.</summary>
    IReadOnlyDictionary<CommodityId, int> Hold { get; }

    event EventHandler? CargoChanged;

    void Start();

    void Stop();

    /// <summary>Optimistic update on MarketBuy; the real Cargo.json overwrites it moments later.</summary>
    void ApplyPurchase(CommodityId commodity, int count);
}
