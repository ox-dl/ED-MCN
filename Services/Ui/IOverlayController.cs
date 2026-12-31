namespace ED_MCN.Services.Ui;

/// <summary>Shows and hides the overlay, so view models never touch a Window.</summary>
public interface IOverlayController
{
    bool IsVisible { get; }

    /// <summary>True while the overlay accepts the mouse so it can be dragged.</summary>
    bool IsMovable { get; }

    void Show();

    void Hide();

    void Toggle();

    void ToggleMovable();
}
