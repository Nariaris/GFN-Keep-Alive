using System.ComponentModel;
using System.Runtime.InteropServices;
using GFNKeepAlive.Interop;

namespace GFNKeepAlive.Core;

internal sealed class HotkeyHook : IDisposable
{
    private readonly uint _vk;
    // Keep a strong reference to the callback delegate while WH_KEYBOARD_LL is active.
    private readonly Win32.LowLevelKeyboardProc _callback;
    private IntPtr _hook;
    private bool _isDown;
    private bool _disposed;

    public event Action? Pressed;

    public HotkeyHook(uint virtualKey = Win32.VK_F8)
    {
        _vk = virtualKey;
        _callback = OnKeyEvent;
    }

    public void Install()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_hook != IntPtr.Zero)
            return;

        _hook = Win32.SetWindowsHookEx(
            Win32.WH_KEYBOARD_LL,
            _callback,
            Win32.GetModuleHandle(null),
            0);

        if (_hook == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to install keyboard hook.");
    }

    private IntPtr OnKeyEvent(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = wParam.ToInt32();
            bool down = msg is Win32.WM_KEYDOWN or Win32.WM_SYSKEYDOWN;
            bool up = msg is Win32.WM_KEYUP or Win32.WM_SYSKEYUP;

            if (down || up)
            {
                var info = Marshal.PtrToStructure<Win32.KBDLLHOOKSTRUCT>(lParam);
                if (info.vkCode == _vk && (info.flags & Win32.LLKHF_INJECTED) == 0)
                {
                    if (down && !_isDown)
                    {
                        _isDown = true;
                        Pressed?.Invoke();
                    }
                    else if (up)
                    {
                        _isDown = false;
                    }
                }
            }
        }

        return Win32.CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        if (_hook != IntPtr.Zero)
        {
            Win32.UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }
}
