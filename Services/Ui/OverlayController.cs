using System;

namespace ED_MCN.Services.Ui;

/// <summary>Owns the overlay window instance.</summary>
public sealed class OverlayController : IOverlayController
{
    private readonly Func<IOverlayWindow> _overlayFactory;
    private IOverlayWindow? _overlay;

    public OverlayController(Func<IOverlayWindow> overlayFactory) => _overlayFactory = overlayFactory;

    public void Apply(OverlayMode mode)
    {
        if (mode == OverlayMode.Off)
        {
            _overlay?.Hide();
            return;
        }

        _overlay ??= _overlayFactory();
        _overlay.SetPinned(mode == OverlayMode.Fixed);
        _overlay.Show();
    }
}
