using System.Diagnostics;
using System.Text;
using GFNKeepAlive.Interop;

namespace GFNKeepAlive.Core;

internal enum GfnStatus
{
    NotRunning,
    Background,
    Focused
}

internal static class GfnWindow
{
    private static readonly uint SelfPid = (uint)Environment.ProcessId;

    private static readonly HashSet<string> Browsers = new(StringComparer.OrdinalIgnoreCase)
    {
        "chrome", "msedge", "firefox", "brave", "opera", "opera_gx",
        "vivaldi", "arc", "waterfox", "librewolf", "chromium"
    };

    public static bool IsForeground()
    {
        IntPtr hwnd = Win32.GetForegroundWindow();
        if (hwnd == IntPtr.Zero)
            return false;

        _ = Win32.GetWindowThreadProcessId(hwnd, out uint pid);
        if (pid == 0 || pid == SelfPid)
            return false;

        string proc = GetProcessName(pid);
        string title = GetWindowTitle(hwnd);
        return Matches(proc, title);
    }

    public static bool Matches(string processName, string windowTitle)
    {
        if (processName.Contains("geforcenow", StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.IsNullOrEmpty(windowTitle))
            return false;

        bool mentionsGfn =
            windowTitle.Contains("geforce now", StringComparison.OrdinalIgnoreCase) ||
            windowTitle.Contains("geforcenow", StringComparison.OrdinalIgnoreCase);

        if (!mentionsGfn)
            return false;

        if (windowTitle.Equals("GeForce NOW", StringComparison.OrdinalIgnoreCase) ||
            windowTitle.EndsWith("on GeForce NOW", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return Browsers.Contains(processName) ||
               processName.Contains("nvidia", StringComparison.OrdinalIgnoreCase) ||
               processName.Contains("gfn", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsRunningInBackground()
    {
        Process[] procs;
        try
        {
            procs = Process.GetProcesses();
        }
        catch
        {
            return false;
        }

        bool found = false;
        foreach (Process p in procs)
        {
            try
            {
                if (!found && (uint)p.Id != SelfPid)
                {
                    string name = p.ProcessName;
                    if (name.Contains("geforcenow", StringComparison.OrdinalIgnoreCase))
                    {
                        found = true;
                    }
                    else if (Browsers.Contains(name))
                    {
                        string title = p.MainWindowTitle;
                        if (title.Contains("geforce now", StringComparison.OrdinalIgnoreCase) ||
                            title.Contains("geforcenow", StringComparison.OrdinalIgnoreCase))
                        {
                            found = true;
                        }
                    }
                }
            }
            catch
            {
            }
            finally
            {
                p.Dispose();
            }
        }

        return found;
    }

    private static string GetProcessName(uint pid)
    {
        // QueryFullProcessImageName works even against elevated processes where Process.MainModule fails.
        IntPtr handle = Win32.OpenProcess(Win32.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (handle != IntPtr.Zero)
        {
            try
            {
                uint size = 1024;
                var buf = new StringBuilder((int)size);
                if (Win32.QueryFullProcessImageName(handle, 0, buf, ref size) && size > 0)
                    return Path.GetFileNameWithoutExtension(buf.ToString());
            }
            finally
            {
                Win32.CloseHandle(handle);
            }
        }

        try
        {
            using Process p = Process.GetProcessById((int)pid);
            return p.ProcessName;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static string GetWindowTitle(IntPtr hwnd)
    {
        int len = Win32.GetWindowTextLength(hwnd);
        if (len <= 0)
            return string.Empty;

        var buf = new StringBuilder(len + 1);
        int copied = Win32.GetWindowText(hwnd, buf, buf.Capacity);
        return copied > 0 ? buf.ToString() : string.Empty;
    }
}
