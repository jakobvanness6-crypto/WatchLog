using System.Runtime.InteropServices;
using System.Text;

namespace Watchlog.App;

/// <summary>Plain window and screen helpers (the AutoHotkey Win* and Pixel commands the old Watchlog used).</summary>
internal static class Win
{
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc fn, IntPtr p);
    private delegate bool EnumProc(IntPtr h, IntPtr p);
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(IntPtr h, EnumProc fn, IntPtr p);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] private static extern bool MoveWindow(IntPtr h, int x, int y, int w, int hh, bool repaint);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr h, StringBuilder sb, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr h, StringBuilder sb, int n);
    [DllImport("user32.dll")] private static extern int GetWindowTextLength(IntPtr h);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr h, int idx);
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, StringBuilder l);
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] private static extern uint GetPixel(IntPtr dc, int x, int y);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string? title);

    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(POINT p, uint flags);
    [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr mon, ref MONITORINFO mi);
    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct MONITORINFO { public int Size; public RECT Monitor, Work; public uint Flags; }

    /// <summary>The usable area (without the taskbar) of the screen a point is on, or null when it's on none.</summary>
    public static (int L, int T, int R, int B)? WorkAreaAt(int x, int y)
    {
        var m = MonitorFromPoint(new POINT { X = x, Y = y }, 0);
        if (m == IntPtr.Zero)
            return null;
        var mi = new MONITORINFO { Size = Marshal.SizeOf<MONITORINFO>() };
        return GetMonitorInfo(m, ref mi) ? (mi.Work.Left, mi.Work.Top, mi.Work.Right, mi.Work.Bottom) : null;
    }

    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }

    public static string Title(IntPtr h)
    {
        int n = GetWindowTextLength(h);
        if (n <= 0)
            return "";
        var sb = new StringBuilder(n + 1);
        GetWindowText(h, sb, sb.Capacity);
        return sb.ToString();
    }

    public static string Class(IntPtr h)
    {
        var sb = new StringBuilder(256);
        GetClassName(h, sb, sb.Capacity);
        return sb.ToString();
    }

    public static bool Exists(IntPtr h) => h != IntPtr.Zero && Native.IsWindow(h);
    public static bool IsTool(IntPtr h) => (GetWindowLong(h, -20) & 0x80) != 0;
    public static bool Minimized(IntPtr h) => IsIconic(h);
    public static bool Maximized(IntPtr h) => IsZoomed(h);
    public static int Pid(IntPtr h) { GetWindowThreadProcessId(h, out var p); return (int)p; }
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

    public static (int X, int Y, int W, int H) Rect(IntPtr h)
    {
        GetWindowRect(h, out var r);
        return (r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
    }

    /// <summary>Every visible top-level window, front to back.</summary>
    public static List<IntPtr> All(Func<IntPtr, bool>? where = null)
    {
        var list = new List<IntPtr>();
        EnumWindows((h, _) =>
        {
            if (IsWindowVisible(h) && (where is null || where(h)))
                list.Add(h);
            return true;
        }, IntPtr.Zero);
        return list;
    }

    /// <summary>Windows of a program (exe name) whose title matches (a regex, or any title when null).</summary>
    public static List<IntPtr> Of(string exe, System.Text.RegularExpressions.Regex? title = null, string? cls = null) =>
        All(h => Hands.ExeOf(h).Equals(exe, StringComparison.OrdinalIgnoreCase)
            && (title is null || title.IsMatch(Title(h)))
            && (cls is null || Class(h) == cls));

    public static void Restore(IntPtr h) => ShowWindow(h, 9);
    public static void Maximize(IntPtr h) => ShowWindow(h, 3);
    public static void Minimize(IntPtr h) => ShowWindow(h, 6);
    public static void Move(IntPtr h, int x, int y, int w, int hh) => MoveWindow(h, x, y, w, hh, true);
    public static void Move(IntPtr h, int x, int y) { var r = Rect(h); MoveWindow(h, x, y, r.W, r.H, true); }
    public static void Close(IntPtr h) => PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero);

    /// <summary>The windows inside a window (buttons, toolbars, text).</summary>
    public static List<IntPtr> Children(IntPtr h)
    {
        var list = new List<IntPtr>();
        EnumChildWindows(h, (c, _) => { list.Add(c); return true; }, IntPtr.Zero);
        return list;
    }

    public static string Text(IntPtr h)
    {
        var sb = new StringBuilder(4096);
        SendMessage(h, 0x000D, new IntPtr(sb.Capacity), sb);    // WM_GETTEXT
        return sb.ToString();
    }

    /// <summary>All the text in a dialog (its static text and buttons).</summary>
    public static string DialogText(IntPtr h) => Title(h) + " " + string.Join(" ", Children(h).Select(Text));

    public static int Msg(IntPtr h, uint msg, int w = 0, int l = 0) => (int)SendMessage(h, msg, new IntPtr(w), new IntPtr(l));

    public static IntPtr Child(IntPtr parent, string cls) => FindWindowEx(parent, IntPtr.Zero, cls, null);

    /// <summary>A click on a control without moving the mouse (BM_CLICK for buttons, a posted click inside others).</summary>
    public static void ClickControl(IntPtr ctrl, int x, int y)
    {
        var lp = new IntPtr((y << 16) | (x & 0xFFFF));
        PostMessage(ctrl, 0x0201, new IntPtr(1), lp);
        PostMessage(ctrl, 0x0202, IntPtr.Zero, lp);
    }

    public static void Press(IntPtr button) => PostMessage(button, 0x00F5, IntPtr.Zero, IntPtr.Zero);   // BM_CLICK

    /// <summary>The colour on the screen at a point.</summary>
    public static uint Pixel(int x, int y)
    {
        var dc = GetDC(IntPtr.Zero);
        try { return GetPixel(dc, x, y); }
        finally { ReleaseDC(IntPtr.Zero, dc); }
    }

    /// <summary>Waits up to ms for a window to appear; null when it doesn't.</summary>
    public static IntPtr Wait(Func<IntPtr> find, int ms, int step = 50)
    {
        var until = Environment.TickCount64 + ms;
        while (true)
        {
            var h = find();
            if (h != IntPtr.Zero)
                return h;
            if (Environment.TickCount64 >= until)
                return IntPtr.Zero;
            Thread.Sleep(step);
        }
    }

    /// <summary>Waits up to ms for a window to close.</summary>
    public static bool WaitClose(IntPtr h, int ms)
    {
        var until = Environment.TickCount64 + ms;
        while (Exists(h) && Environment.TickCount64 < until)
            Thread.Sleep(30);
        return !Exists(h);
    }
}
