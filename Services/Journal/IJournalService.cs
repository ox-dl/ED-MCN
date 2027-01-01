using System;

namespace ED_MCN.Services.Journal;

/// <summary>Watches the journal. Events are raised on a background thread.</summary>
public interface IJournalService
{
    event EventHandler<ColonyProjectUpdatedEventArgs>? ProjectUpdated;

    /// <summary>A Docked/Location/CarrierJump event gave a name to a MarketID.</summary>
    event EventHandler<StationIdentifiedEventArgs>? StationIdentified;

    event EventHandler<CommodityPurchasedEventArgs>? CommodityPurchased;

    event EventHandler<LocationChangedEventArgs>? LocationChanged;

    /// <summary>The ship or its cargo racks changed.</summary>
    event EventHandler<CargoCapacityChangedEventArgs>? CargoCapacityChanged;

    void Start();

    void Stop();
}
