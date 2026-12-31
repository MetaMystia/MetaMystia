using System;
using System.Runtime.InteropServices;
using System.Text;

namespace MetaMystia.SplitScreen;

/// <summary>两个游戏窗口的位置和样式。两个窗口都是顶层窗口，不建立父子关系，避免一方卡住时拖住另一方的消息循环。</summary>
public static class SplitWindow
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int Left, Top, Right, Bottom;
        public readonly int Width => Right - Left;
        public readonly int Height => Bottom - Top;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect Monitor, Work;
        public uint Flags;
    }

    private delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);

    [DllImport("user32")] private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern int GetClassNameW(IntPtr window, StringBuilder name, int size);
    [DllImport("user32")] private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);
    [DllImport("user32")] private static extern bool GetMonitorInfoW(IntPtr monitor, ref MonitorInfo info);
    [DllImport("user32")] private static extern bool GetWindowRect(IntPtr window, out Rect rect);
    [DllImport("user32")] private static extern IntPtr GetWindowLongPtrW(IntPtr window, int index);
    [DllImport("user32")] private static extern IntPtr SetWindowLongPtrW(IntPtr window, int index, IntPtr value);
    [DllImport("user32")] private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
    [DllImport("user32")] private static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32")] private static extern bool IsIconic(IntPtr window);
    [DllImport("user32")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] private static extern bool SetForegroundWindow(IntPtr window);

    private const int StyleIndex = -16, ExtendedStyleIndex = -20;
    private const long Popup = 0x80000000, Visible = 0x10000000, NoActivate = 0x08000000, ToolWindow = 0x80, AppWindow = 0x40000;
    private const uint KeepSize = 0x1, KeepPosition = 0x2, KeepOrder = 0x4, DoNotActivate = 0x10, FrameChanged = 0x20;
    private const int HideWindow = 0, ShowNoActivate = 4, Minimize = 7;

    /// <summary>本进程的 Unity 主窗口；BepInEx 控制台等其他窗口不算。</summary>
    public static IntPtr Find()
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows((window, _) =>
        {
            GetWindowThreadProcessId(window, out var process);
            if (process != Environment.ProcessId) return true;
            var name = new StringBuilder(64);
            GetClassNameW(window, name, name.Capacity);
            if (name.ToString() != "UnityWndClass") return true;
            found = window;
            return false;
        }, IntPtr.Zero);
        return found;
    }

    public static Rect MonitorArea(IntPtr window)
    {
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        GetMonitorInfoW(MonitorFromWindow(window, 2), ref info);
        return info.Monitor;
    }

    public static Rect Area(IntPtr window)
    {
        GetWindowRect(window, out var rect);
        return rect;
    }

    public static long GetStyle(IntPtr window) => (long)GetWindowLongPtrW(window, StyleIndex);
    public static void SetStyle(IntPtr window, long style) => SetWindowLongPtrW(window, StyleIndex, (IntPtr)style);
    public static void SetBorderless(IntPtr window) => SetStyle(window, Popup | Visible);

    /// <summary>2P 窗口附属于 1P 窗口：点击也不获得焦点，键盘始终留在 1P；不单独出现在任务栏和切换列表中。</summary>
    public static void MakeCompanion(IntPtr window)
    {
        ShowWindow(window, HideWindow);
        var style = (long)GetWindowLongPtrW(window, ExtendedStyleIndex);
        SetWindowLongPtrW(window, ExtendedStyleIndex, (IntPtr)(style & ~AppWindow | NoActivate | ToolWindow));
        ShowWindow(window, ShowNoActivate);
    }

    public static void Place(IntPtr window, int x, int y, int width, int height) =>
        SetWindowPos(window, IntPtr.Zero, x, y, width, height, KeepOrder | DoNotActivate | FrameChanged);

    public static void Raise(IntPtr window) =>
        SetWindowPos(window, IntPtr.Zero, 0, 0, 0, 0, KeepSize | KeepPosition | DoNotActivate);

    public static bool IsMinimized(IntPtr window) => IsIconic(window);
    public static void SetMinimized(IntPtr window, bool minimized) => ShowWindow(window, minimized ? Minimize : ShowNoActivate);
    public static bool IsForeground(IntPtr window) => GetForegroundWindow() == window;

    public static bool IsForegroundProcess(int process)
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out var owner);
        return owner == process;
    }

    public static void Focus(IntPtr window) => SetForegroundWindow(window);
}
