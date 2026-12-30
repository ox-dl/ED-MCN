using System;

namespace ED_MCN.Services.Journal;

/// <summary>Watches the journal. Events are raised on a background thread.</summary>
public interface IJournalService
{
    /// <summary>A ColonisationConstructionDepot event was read.</summary>
    event EventHandler<ColonyProjectUpdatedEventArgs>? ProjectUpdated;

    /// <summary>A Docked/Location/CarrierJump event gave a name to a MarketID.</summary>
    event EventHandler<StationIdentifiedEventArgs>? StationIdentified;

    /// <summary>A MarketBuy event was read: the Commander now carries those units.</summary>
    event EventHandler<CommodityPurchasedEventArgs>? CommodityPurchased;

    /// <summary>Docked, Undocked, Location, FSDJump or CarrierJump changed where the ship is.</summary>
    event EventHandler<LocationChangedEventArgs>? LocationChanged;

    /// <summary>Replays the recent journal files, then tails the active one.</summary>
    void Start();

    void Stop();
}
