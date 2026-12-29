using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace UIFramework;

/// <summary>Where the window opens: the place it was closed at (<see cref="LayoutFile.WindowPlace"/>), as long as the
/// monitors there are show it.</summary>
public static class WindowPlace
{
    /// <summary>The invisible frame Windows puts left, right and under a window: a snapped one reaches that far past
    /// the monitor's edge.</summary>
    private const double Frame = 8;

    /// <summary>The place to open at for the one the layout file keeps. Null, for the middle of the screen: there is
    /// none, or no monitor shows any of the window there (one unplugged, a hand edit). A window that would reach past
    /// the monitors is moved back onto the one that shows most of it; one across two monitors stays.</summary>
    public static Point? Opening(Point? kept, Size size, IReadOnlyList<Rect> monitors)
    {
        if (kept is not Point place || size.IsEmpty)
            return null;
        // Without the invisible frame.
        var seen = new Rect(place.X + Frame, place.Y, Math.Max(1, size.Width - 2 * Frame), Math.Max(1, size.Height - Frame));
        double Shown(Rect monitor)
        {
            var part = Rect.Intersect(monitor, seen);
            return part.IsEmpty ? 0 : part.Width * part.Height;
        }
        if (monitors.Count == 0 || monitors.Sum(Shown) <= 0)
            return null;
        if (monitors.Sum(Shown) >= seen.Width * seen.Height - 1)
            return place;
        Rect on = monitors.OrderByDescending(Shown).First();
        // Larger than the monitor: its top left corner, with the title bar, stays on it.
        double x = Math.Max(on.Left, Math.Min(seen.X, on.Right - seen.Width));
        double y = Math.Max(on.Top, Math.Min(seen.Y, on.Bottom - seen.Height));
        return new Point(x - Frame, y);
    }

    /// <summary>The monitors' areas without the taskbar, in the units a window's place and size are in.</summary>
    public static List<Rect> Monitors()
    {
        var found = new List<Rect>();
        int across = GetSystemMetrics(SmCxScreen);
        double scale = across > 0 && SystemParameters.PrimaryScreenWidth > 0 ? across / SystemParameters.PrimaryScreenWidth : 1;
        bool Add(IntPtr monitor, IntPtr context, IntPtr area, IntPtr data)
        {
            var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
            if (GetMonitorInfo(monitor, ref info))
            {
                NativeRect work = info.Work;
                found.Add(new Rect(work.Left / scale, work.Top / scale, Math.Max(0, work.Right - work.Left) / scale, Math.Max(0, work.Bottom - work.Top) / scale));
            }
            return true;
        }
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, Add, IntPtr.Zero);
        return found;
    }

    /// <summary>Takes the maximize button off a window with a largest width: maximized it would be a strip at the
    /// monitor's left edge. A double click on the title bar does nothing then either.</summary>
    internal static void NoMaximize(Window window) => window.SourceInitialized += (s, e) =>
    {
        IntPtr handle = new WindowInteropHelper(window).Handle;
        SetWindowLong(handle, GwlStyle, GetWindowLong(handle, GwlStyle) & ~WsMaximizeBox);
    };

    private const int SmCxScreen = 0, GwlStyle = -16, WsMaximizeBox = 0x10000;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Whole, Work;
        public uint Flags;
    }

    private delegate bool MonitorFound(IntPtr monitor, IntPtr context, IntPtr area, IntPtr data);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(IntPtr context, IntPtr clip, MonitorFound found, IntPtr data);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr window, int index, int value);
}
