using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using ED_MCN.Services.Ui;
using ED_MCN.ViewModels;

namespace ED_MCN.Views;

public partial class OverlayWindow : Window, IOverlayWindow
{
    private const int GwlExStyle = -20;
    private const int WsExNoActivate = 0x08000000;
    private const int WsExToolWindow = 0x00000080;

    private const uint MonitorDefaultToNearest = 2;

    private const double ScreenMargin = 16;

    private Point _grabPoint;

    public OverlayWindow(OverlayViewModel viewModel)
    {
        InitializeComponent();

        // Not CenterScreen: the window has no width yet while there is nothing to show.
        Left = (SystemParameters.PrimaryScreenWidth - Shell.Width) / 2;

        DataContext = viewModel;
        viewModel.PropertyChanged += OnViewModelChanged;
    }

    public void SetPinned(bool pinned)
    {
        if (DataContext is OverlayViewModel viewModel) viewModel.IsPinned = pinned;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        ApplyExtendedStyles();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);

        // The panel grows with its lines: near an edge it would spill off the screen.
        var handle = new WindowInteropHelper(this).Handle;
        if (handle != IntPtr.Zero) MoveWithin(MonitorFromWindow(handle, MonitorDefaultToNearest), Left, Top);
    }

    // Not DragMove: it triggers Windows Snap and is unreliable on a window that never activates.
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);

        _grabPoint = e.GetPosition(this);
        CaptureMouse();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!IsMouseCaptured) return;

        var position = e.GetPosition(this);
        var offset = position - _grabPoint;

        // The monitor under the cursor, so the panel can still be carried to another screen.
        var cursor = PointToScreen(position);
        var monitor = MonitorFromPoint(
            new NativePoint { X = (int)cursor.X, Y = (int)cursor.Y }, MonitorDefaultToNearest);

        MoveWithin(monitor, Left + offset.X, Top + offset.Y);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        ReleaseMouseCapture();
    }

    private void MoveWithin(IntPtr monitor, double left, double top)
    {
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (PresentationSource.FromVisual(this)?.CompositionTarget is not { } target
            || !GetMonitorInfo(monitor, ref info)) return;

        // Full bounds, not the work area: the game covers the taskbar.
        var topLeft = target.TransformFromDevice.Transform(new Point(info.Monitor.Left, info.Monitor.Top));
        var bottomRight = target.TransformFromDevice.Transform(new Point(info.Monitor.Right, info.Monitor.Bottom));

        // Max last: a panel larger than the screen keeps its top-left corner visible.
        Left = Math.Max(topLeft.X + ScreenMargin, Math.Min(left, bottomRight.X - ScreenMargin - ActualWidth));
        Top = Math.Max(topLeft.Y + ScreenMargin, Math.Min(top, bottomRight.Y - ScreenMargin - ActualHeight));
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(OverlayViewModel.SelectedTab) or nameof(OverlayViewModel.IsPanelVisible))) return;

        // Once laid out: the tab may be new, or the panel may have been hidden until now.
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, ShowSelectedTab);
    }

    private void ShowSelectedTab()
    {
        LinesScroll.ScrollToTop();

        if (DataContext is OverlayViewModel viewModel
            && TabsList.ItemContainerGenerator.ContainerFromItem(viewModel.SelectedTab) is FrameworkElement tab)
        {
            tab.BringIntoView();
        }
    }

    private void OnTabsWheel(object sender, MouseWheelEventArgs e)
    {
        TabsScroll.ScrollToHorizontalOffset(TabsScroll.HorizontalOffset - e.Delta);
        e.Handled = true;
    }

    private void ApplyExtendedStyles()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;

        // NoActivate leaves the focus in the game while dragging; ToolWindow keeps it out of Alt-Tab.
        var style = GetWindowLong(handle, GwlExStyle);
        SetWindowLong(handle, GwlExStyle, style | WsExNoActivate | WsExToolWindow);
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(NativePoint point, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect WorkArea;
        public uint Flags;
    }
}
