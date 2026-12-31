namespace ED_MCN.Services.Ui;

/// <summary>The overlay window seen from the controller, which must not reference Views.</summary>
public interface IOverlayWindow
{
    bool IsVisible { get; }

    void Show();

    void Hide();

    /// <summary>Movable drops the click-through style, otherwise the drag never reaches the window.</summary>
    void SetMovable(bool movable);
}
