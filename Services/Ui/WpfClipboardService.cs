using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;

namespace ED_MCN.Services.Ui;

/// <inheritdoc cref="IClipboardService"/>
public sealed class WpfClipboardService : IClipboardService
{
    private const int Attempts = 3;
    private const int RetryDelayMs = 80;

    public bool TryCopy(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;

        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            try
            {
                // SetDataObject with copy:true leaves the text available after the app exits.
                Clipboard.SetDataObject(text, true);
                return true;
            }
            catch (COMException)
            {
                // Another process holds the clipboard open; it rarely keeps it for long.
                Thread.Sleep(RetryDelayMs);
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        return false;
    }
}
