namespace ED_MCN.Services.Ui;

public enum OverlayMode
{
    /// <summary>Always on screen, even with nothing to buy.</summary>
    Fixed,

    /// <summary>On screen only when the current station sells something a colony needs.</summary>
    Auto,

    /// <summary>Never on screen.</summary>
    Off,
}
