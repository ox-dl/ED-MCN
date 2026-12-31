using System;

namespace ED_MCN.Services.Ui;

/// <summary>Owns the overlay window instance.</summary>
public sealed class OverlayController : IOverlayController
{
    private readonly Func<IOverlayWindow> _overlayFactory;
    private IOverlayWindow? _overlay;

    public OverlayController(Func<IOverlayWindow> overlayFactory) => _overlayFactory = overlayFactory;

    public bool IsVisible => _overlay is { IsVisible: true };

    public bool IsMovable { get; private set; }

    public void Show()
    {
        _overlay ??= _overlayFactory();
        _overlay.Show();
    }

    public void Hide()
    {
        // Leaving it unlocked would keep it swallowing clicks the next time it is shown.
        if (IsMovable) ToggleMovable();
        _overlay?.Hide();
    }

    public void Toggle()
    {
        if (IsVisible) Hide();
        else Show();
    }

    public void ToggleMovable()
    {
        if (_overlay is null) return;

        IsMovable = !IsMovable;
        _overlay.SetMovable(IsMovable);
    }
}
