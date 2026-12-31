namespace ED_MCN.Services.Ui;

public interface IOverlayWindow
{
    void Show();

    void Hide();

    /// <summary>Pinned keeps the panel on screen even when there is nothing to buy.</summary>
    void SetPinned(bool pinned);
}
