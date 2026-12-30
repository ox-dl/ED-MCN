using System;
using System.Windows;

namespace ED_MCN.Services.Ui;

/// <summary>Owns the overlay window instance.</summary>
public sealed class OverlayController : IOverlayController
{
    private readonly Func<Window> _overlayFactory;
    private Window? _overlay;

    public OverlayController(Func<Window> overlayFactory) => _overlayFactory = overlayFactory;

    public bool IsVisible => _overlay is { IsVisible: true };

    public void Show()
    {
        _overlay ??= _overlayFactory();
        _overlay.Show();
    }

    public void Hide() => _overlay?.Hide();

    public void Toggle()
    {
        if (IsVisible) Hide();
        else Show();
    }
}
