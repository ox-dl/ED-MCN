namespace ED_MCN.Services.Ui;

/// <summary>Shows and hides the overlay, so view models never touch a Window.</summary>
public interface IOverlayController
{
    bool IsVisible { get; }

    void Show();

    void Hide();

    void Toggle();
}
