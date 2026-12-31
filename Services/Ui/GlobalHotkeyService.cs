using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace ED_MCN.Services.Ui;

/// <summary>
/// Registers the shortcuts on a message-only window, so they work while Elite Dangerous
/// has focus and do not depend on any of the app's windows being open.
/// </summary>
public sealed class GlobalHotkeyService : IHotkeyService, IDisposable
{
    private const int WmHotkey = 0x0312;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;

    /// <summary>Held keys must not fire repeatedly.</summary>
    private const uint ModNoRepeat = 0x4000;

    private const uint VkO = 0x4F;
    private const uint VkM = 0x4D;

    /// <summary>Ctrl+Alt combinations: Elite Dangerous binds almost nothing there by default.</summary>
    private static readonly (HotkeyAction Action, uint Modifiers, uint Key)[] Shortcuts =
    {
        (HotkeyAction.ToggleOverlay, ModControl | ModAlt | ModNoRepeat, VkO),
        (HotkeyAction.ToggleOverlayMove, ModControl | ModAlt | ModNoRepeat, VkM),
    };

    private HwndSource? _source;

    public event EventHandler<HotkeyAction>? Pressed;

    public IReadOnlyList<HotkeyAction> Start()
    {
        var refused = new List<HotkeyAction>();
        if (_source is not null) return refused;

        _source = CreateMessageWindow();
        _source.AddHook(OnWindowMessage);

        for (var id = 0; id < Shortcuts.Length; id++)
        {
            var (action, modifiers, key) = Shortcuts[id];
            if (!RegisterHotKey(_source.Handle, id, modifiers, key)) refused.Add(action);
        }

        return refused;
    }

    public void Stop()
    {
        if (_source is null) return;

        for (var id = 0; id < Shortcuts.Length; id++) UnregisterHotKey(_source.Handle, id);

        _source.RemoveHook(OnWindowMessage);
        _source.Dispose();
        _source = null;
    }

    public void Dispose() => Stop();

    private static HwndSource CreateMessageWindow()
    {
        const int hwndMessage = -3;
        return new HwndSource(new HwndSourceParameters("ED-MCN.Hotkeys")
        {
            ParentWindow = new IntPtr(hwndMessage),
            WindowStyle = 0,
        });
    }

    private IntPtr OnWindowMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != WmHotkey) return IntPtr.Zero;

        var id = wParam.ToInt32();
        if (id < 0 || id >= Shortcuts.Length) return IntPtr.Zero;

        handled = true;
        Pressed?.Invoke(this, Shortcuts[id].Action);
        return IntPtr.Zero;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
