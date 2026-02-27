using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace MeetingScribe.App.Helpers;

/// <summary>
/// Registers a system-wide hotkey (Ctrl+Shift+R) via Win32 P/Invoke.
/// When pressed, fires the HotkeyPressed event regardless of which app has focus.
/// </summary>
public sealed class GlobalHotkeyManager : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const int HOTKEY_ID = 9000;

    // Modifier flags
    private const uint MOD_CTRL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_NOREPEAT = 0x4000;

    // Virtual key for 'R'
    private const uint VK_R = 0x52;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private IntPtr _windowHandle;
    private HwndSource? _source;
    private bool _registered;

    public event EventHandler? HotkeyPressed;

    public bool Register(Window window)
    {
        var helper = new WindowInteropHelper(window);
        _windowHandle = helper.Handle;
        _source = HwndSource.FromHwnd(_windowHandle);
        _source?.AddHook(WndProc);

        _registered = RegisterHotKey(
            _windowHandle,
            HOTKEY_ID,
            MOD_CTRL | MOD_SHIFT | MOD_NOREPEAT,
            VK_R);

        return _registered;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
        {
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_registered)
        {
            UnregisterHotKey(_windowHandle, HOTKEY_ID);
            _registered = false;
        }
        _source?.RemoveHook(WndProc);
    }
}
