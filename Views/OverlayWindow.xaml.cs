using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using ED_MCN.Services.Ui;
using ED_MCN.ViewModels;

namespace ED_MCN.Views;

/// <summary>Interaction logic for OverlayWindow.xaml. Click-through, never focused.</summary>
public partial class OverlayWindow : Window, IOverlayWindow
{
    private const int GwlExStyle = -20;
    private const int WsExTransparent = 0x00000020;
    private const int WsExNoActivate = 0x08000000;
    private const int WsExToolWindow = 0x00000080;

    private static readonly Brush MovableBorder = new SolidColorBrush(Color.FromRgb(0xFF, 0x8C, 0x0D));

    private bool _isMovable;

    public OverlayWindow(OverlayViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    public void SetMovable(bool movable)
    {
        _isMovable = movable;
        ApplyExtendedStyles();

        Shell.BorderBrush = movable ? MovableBorder : Brushes.Transparent;
        if (DataContext is OverlayViewModel viewModel) viewModel.IsMovable = movable;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        ApplyExtendedStyles();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);

        // Only reachable while movable: the click-through style eats the event otherwise.
        if (_isMovable) DragMove();
    }

    private void ApplyExtendedStyles()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;

        // ToolWindow keeps it out of Alt-Tab in both modes.
        var style = GetWindowLong(handle, GwlExStyle) | WsExToolWindow;

        if (_isMovable) style &= ~(WsExTransparent | WsExNoActivate);
        else style |= WsExTransparent | WsExNoActivate;

        SetWindowLong(handle, GwlExStyle, style);
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
}
