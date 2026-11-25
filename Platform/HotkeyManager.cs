using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace WarnFlip.Platform;

/// <summary>
/// 全局热键 Alt+/。
/// 用 <c>RegisterHotKey</c>（标准 API，不钩键盘），挂在主窗口句柄上。
/// 生命周期与「窗口置顶」勾选绑定：置顶 = 常驻待命 = 授权热键（规范 §2.2）。
/// </summary>
internal sealed class HotkeyManager : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 0xB10F;

    private const uint ModAlt = 0x0001;
    private const uint ModNoRepeat = 0x4000;
    private const uint VkOem2 = 0xBF; // 美式键盘上的 '/'

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private readonly Action _onPressed;
    private HwndSource? _source;
    private IntPtr _hwnd;
    private bool _registered;

    public HotkeyManager(Action onPressed) => _onPressed = onPressed;

    public bool IsRegistered => _registered;

    public bool TryRegister(IntPtr hwnd)
    {
        if (_registered)
            return true;

        if (hwnd == IntPtr.Zero)
            return false;

        _hwnd = hwnd;
        _registered = RegisterHotKey(hwnd, HotkeyId, ModAlt | ModNoRepeat, VkOem2);
        if (!_registered)
            return false;

        _source = HwndSource.FromHwnd(hwnd);
        _source?.AddHook(WndProc);
        return true;
    }

    public void Unregister()
    {
        if (!_registered)
            return;

        _source?.RemoveHook(WndProc);
        _source = null;
        UnregisterHotKey(_hwnd, HotkeyId);
        _registered = false;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            _onPressed();
        }

        return IntPtr.Zero;
    }

    public void Dispose() => Unregister();
}
