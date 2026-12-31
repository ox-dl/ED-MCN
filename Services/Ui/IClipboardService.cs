namespace ED_MCN.Services.Ui;

/// <summary>Copies text to the Windows clipboard, so view models stay free of WPF.</summary>
public interface IClipboardService
{
    /// <summary>Returns false when Windows refused access, which happens when another app holds it.</summary>
    bool TryCopy(string text);
}
