using System;
using System.Collections.Generic;

namespace ED_MCN.Services.Ui;

/// <summary>What the Commander can trigger without leaving the game.</summary>
public enum HotkeyAction
{
    /// <summary>Show or hide the overlay.</summary>
    ToggleOverlay,

    /// <summary>Unlock the overlay so it can be dragged, or lock it again.</summary>
    ToggleOverlayMove,
}

/// <summary>System-wide shortcuts, the only way to drive the overlay while the game has focus.</summary>
public interface IHotkeyService
{
    event EventHandler<HotkeyAction>? Pressed;

    /// <summary>Registers the shortcuts and returns those Windows refused, usually already taken.</summary>
    IReadOnlyList<HotkeyAction> Start();

    void Stop();
}
