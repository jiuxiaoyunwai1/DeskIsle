using System.Runtime.InteropServices;

namespace DeskIsleWin;

[StructLayout(LayoutKind.Sequential)]
public struct RECT
{
    public int Left;
    public int Top;
    public int Right;
    public int Bottom;

    public int Width => Right - Left;
    public int Height => Bottom - Top;

    public Rect ToRect() => new(Left, Top, Width, Height);

    public static RECT FromRect(Rect rect) => new()
    {
        Left = (int)Math.Round(rect.Left),
        Top = (int)Math.Round(rect.Top),
        Right = (int)Math.Round(rect.Right),
        Bottom = (int)Math.Round(rect.Bottom)
    };

    public override string ToString() => $"({Left},{Top},{Right},{Bottom})";
}

[StructLayout(LayoutKind.Sequential)]
public struct POINT
{
    public int X;
    public int Y;
}

public sealed class MonitorInfo
{
    public string DeviceName { get; init; } = "";
    public RECT Monitor { get; init; }
    public RECT Work { get; init; }
    public uint Dpi { get; init; } = 96;
    public bool Primary { get; init; }

    public double Scale => Dpi / 96.0;
}

public static class Native
{
    public const int GWL_STYLE = -16;
    public const int GWL_EXSTYLE = -20;

    public const long WS_CHILD = 0x40000000L;
    public const long WS_POPUP = 0x80000000L;
    public const long WS_EX_TOOLWINDOW = 0x00000080L;
    public const long WS_EX_APPWINDOW = 0x00040000L;
    public const long WS_EX_NOACTIVATE = 0x08000000L;

    public static readonly IntPtr HWND_TOP = IntPtr.Zero;
    public static readonly IntPtr HWND_BOTTOM = new(1);
    public static readonly IntPtr HWND_TOPMOST = new(-1);
    public static readonly IntPtr HWND_NOTOPMOST = new(-2);

    public const uint SWP_NOSIZE = 0x0001;
    public const uint SWP_NOMOVE = 0x0002;
    public const uint SWP_NOZORDER = 0x0004;
    public const uint SWP_NOACTIVATE = 0x0010;
    public const uint SWP_FRAMECHANGED = 0x0020;
    public const uint SWP_SHOWWINDOW = 0x0040;

    public const uint WM_MOUSEACTIVATE = 0x0021;
    public const int MA_NOACTIVATE = 3;

    private const uint MONITORINFOF_PRIMARY = 1;

    private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdc, ref RECT lprcMonitor, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MONITORINFOEX
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szDevice;
    }

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX lpmi);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForSystem();

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    public static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    public static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetTopWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? lpClassName, string? lpWindowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr childAfter, string? className, string? windowTitle);

    public static long GetWindowLongPtr(IntPtr hWnd, int index) =>
        IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, index).ToInt64() : GetWindowLong32(hWnd, index);

    public static void SetWindowLongPtr(IntPtr hWnd, int index, long value)
    {
        if (IntPtr.Size == 8)
        {
            SetWindowLongPtr64(hWnd, index, new IntPtr(value));
        }
        else
        {
            SetWindowLong32(hWnd, index, (int)value);
        }
    }

    public static List<MonitorInfo> GetMonitors()
    {
        var list = new List<MonitorInfo>();
        try
        {
            EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMon, IntPtr hdc, ref RECT rect, IntPtr data) =>
            {
                var info = new MONITORINFOEX { cbSize = Marshal.SizeOf<MONITORINFOEX>() };
                if (GetMonitorInfo(hMon, ref info))
                {
                    uint dpi = 96;
                    try
                    {
                        if (GetDpiForMonitor(hMon, 0, out var dpiX, out _) == 0 && dpiX >= 48)
                        {
                            dpi = dpiX;
                        }
                    }
                    catch
                    {
                        try
                        {
                            dpi = GetDpiForSystem();
                        }
                        catch
                        {
                            dpi = 96;
                        }
                    }

                    list.Add(new MonitorInfo
                    {
                        DeviceName = info.szDevice ?? "",
                        Monitor = info.rcMonitor,
                        Work = info.rcWork,
                        Dpi = dpi,
                        Primary = (info.dwFlags & MONITORINFOF_PRIMARY) != 0
                    });
                }

                return true;
            }, IntPtr.Zero);
        }
        catch
        {
            // Fall through to a synthetic monitor so the app still has usable coordinates.
        }

        if (list.Count == 0)
        {
            var work = new RECT { Left = 0, Top = 0, Right = 1920, Bottom = 1040 };
            try
            {
                work = new RECT { Left = 0, Top = 0, Right = (int)SystemParameters.PrimaryScreenWidth, Bottom = (int)SystemParameters.PrimaryScreenHeight };
            }
            catch
            {
                // Defaults above are fine.
            }

            list.Add(new MonitorInfo { DeviceName = @"\\.\DISPLAY1", Monitor = work, Work = work, Dpi = 96, Primary = true });
        }

        return list;
    }

    public static MonitorInfo PrimaryMonitor()
    {
        var monitors = GetMonitors();
        return monitors.FirstOrDefault(m => m.Primary) ?? monitors[0];
    }

    public static MonitorInfo MonitorForRect(RECT rect)
    {
        var monitors = GetMonitors();
        MonitorInfo? best = null;
        long bestArea = 0;
        foreach (var monitor in monitors)
        {
            var left = Math.Max(rect.Left, monitor.Monitor.Left);
            var top = Math.Max(rect.Top, monitor.Monitor.Top);
            var right = Math.Min(rect.Right, monitor.Monitor.Right);
            var bottom = Math.Min(rect.Bottom, monitor.Monitor.Bottom);
            var area = Math.Max(0, right - left) * (long)Math.Max(0, bottom - top);
            if (area > bestArea)
            {
                bestArea = area;
                best = monitor;
            }
        }

        if (best != null)
        {
            return best;
        }

        var cx = (rect.Left + rect.Right) / 2.0;
        var cy = (rect.Top + rect.Bottom) / 2.0;
        return monitors.OrderBy(m => Math.Abs((m.Monitor.Left + m.Monitor.Right) / 2.0 - cx) +
                                      Math.Abs((m.Monitor.Top + m.Monitor.Bottom) / 2.0 - cy)).First();
    }

    /// <summary>Make the window a non-activating tool window that stays off the taskbar and Alt+Tab.</summary>
    public static void ApplyDesktopWindowStyles(IntPtr hWnd)
    {
        var style = GetWindowLongPtr(hWnd, GWL_STYLE);
        style &= ~WS_POPUP;
        SetWindowLongPtr(hWnd, GWL_STYLE, style);
        var exStyle = GetWindowLongPtr(hWnd, GWL_EXSTYLE);
        exStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
        exStyle &= ~WS_EX_APPWINDOW;
        SetWindowLongPtr(hWnd, GWL_EXSTYLE, exStyle);
        _ = SetWindowPos(hWnd, IntPtr.Zero, 0, 0, 0, 0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
    }

    public static void SendToBottom(IntPtr hWnd)
    {
        _ = SetWindowPos(hWnd, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    public static void SetWindowRect(IntPtr hWnd, int x, int y, int width, int height, IntPtr insertAfter)
    {
        _ = SetWindowPos(hWnd, insertAfter, x, y, width, height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
    }

    public static IntPtr ForegroundWindow => GetForegroundWindow();

    /// <summary>Top-level windows ordered from top to bottom (for diagnostics and self-check).</summary>
    public static List<IntPtr> TopLevelWindows()
    {
        var result = new List<IntPtr>();
        var hwnd = GetTopWindow(IntPtr.Zero);
        while (hwnd != IntPtr.Zero)
        {
            result.Add(hwnd);
            hwnd = GetWindow(hwnd, 2 /* GW_HWNDNEXT */);
        }

        return result;
    }

    public static bool IsVisible(IntPtr hWnd) => IsWindowVisible(hWnd);

    // ---- optional embedding into the desktop worker window ----------------

    public static IntPtr FindDesktopHost()
    {
        try
        {
            var progman = FindWindow("Progman", null);
            if (progman == IntPtr.Zero)
            {
                return IntPtr.Zero;
            }

            // Windows 11 (new shell): the desktop icons live directly under Progman.
            var defView = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
            return defView != IntPtr.Zero ? progman : IntPtr.Zero;
        }
        catch
        {
            return IntPtr.Zero;
        }
    }
}
