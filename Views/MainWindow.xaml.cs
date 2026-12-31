using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Navigation;
using ED_MCN.ViewModels;

namespace ED_MCN.Views;

public partial class MainWindow : Window
{
    private const int DwmUseImmersiveDarkMode = 20;
    private const int DwmCaptionColor = 35;
    private const int DwmTextColor = 36;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // Colours need Windows 11. Older versions ignore them and keep a plain dark title bar.
        SetTitleBar(DwmUseImmersiveDarkMode, 1);
        if (TryFindResource("Card") is SolidColorBrush card) SetTitleBar(DwmCaptionColor, ToColorRef(card.Color));
        if (Foreground is SolidColorBrush foreground) SetTitleBar(DwmTextColor, ToColorRef(foreground.Color));
    }

    private void OnLinkClick(object sender, RequestNavigateEventArgs e)
    {
        e.Handled = true;
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
            // No default browser: nothing useful to do.
        }
    }

    private void SetTitleBar(int attribute, int value) =>
        DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, attribute, ref value, sizeof(int));

    /// <summary>Win32 colours are stored as 0x00BBGGRR.</summary>
    private static int ToColorRef(Color color) => color.R | (color.G << 8) | (color.B << 16);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hWnd, int attribute, ref int value, int size);
}
