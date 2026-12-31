namespace ED_MCN.Services.Ui;

public interface IClipboardService
{
    /// <summary>Returns false when Windows refused access, which happens when another app holds it.</summary>
    bool TryCopy(string text);
}
