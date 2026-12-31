namespace ED_MCN.Services.Ui;

/// <summary>Drives the overlay, so view models never touch a Window.</summary>
public interface IOverlayController
{
    void Apply(OverlayMode mode);
}
