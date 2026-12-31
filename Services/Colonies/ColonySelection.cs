using System;

namespace ED_MCN.Services.Colonies;

/// <summary>Colony being looked at, shared by the main window and the overlay.</summary>
public sealed class ColonySelection
{
    private long? _marketId;

    public event EventHandler? Changed;

    /// <summary>Null for every colony.</summary>
    public long? MarketId
    {
        get => _marketId;
        set
        {
            if (_marketId == value) return;

            _marketId = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
