using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using WF = System.Windows.Forms;

namespace Watchlog.App;

/// <summary>
/// The taskbar clock and hiding the taskbar window previews (ClockStart, ClockPlace,
/// ClockTick, PreviewStart and PreviewEvent in Watchlog.ahk). Windows 11 can't move its own
/// clock, so a small click-through clock sits at the left end of the taskbar: 24-hour time with
/// seconds, the date under it. Settings.ini [Clock] Seconds= Date= Monitor= OffsetX= OffsetY=
/// and [Taskbar] PreviewClasses= work as before. On/off lives in last used.ini, this PC only.
/// </summary>
internal static class Taskbar
{
    private static string LastUsed => Path.Combine(Hands.Data.Paths.Data, "last used.ini");
    private static WinIniStore Ini => WinIniStore.Instance;

    // ---- on/off, this PC
    public static bool ClockWanted => Ini.Read(LastUsed, "Clock", "Show", Runner.ModuleDefault("Clock") ? "1" : "0").Trim() != "0";
    public static bool PreviewsWanted => Ini.Read(LastUsed, "Taskbar", "HidePreviews", Runner.ModuleDefault("Previews") ? "1" : "0").Trim() != "0";

    public static void SetClock(bool on)
    {
        Ini.Write(LastUsed, "Clock", "Show", on ? "1" : "0");
        if (on)
            ClockStart();
        else
        {
            ClockStop();
            Hands.Activity("Taskbar clock off (new app)");
        }
        Toast.Show("Taskbar clock " + (on ? "ON" : "OFF"), 1500);
    }

    public static void SetPreviews(bool on)
    {
        Ini.Write(LastUsed, "Taskbar", "HidePreviews", on ? "1" : "0");
        if (on)
            PreviewStart();
        else
        {
            PreviewStop();
            Hands.Activity("Hide taskbar previews off (new app)");
        }
        Toast.Show("Taskbar previews " + (on ? "HIDDEN" : "back on"), 1500);
    }

    /// <summary>Starts whichever of the two is turned on (when the app starts).</summary>
    public static void Start()
    {
        if (ClockWanted)
            ClockStart();
        if (PreviewsWanted)
            PreviewStart();
    }

    public static void Stop()
    {
        ClockStop();
        PreviewStop();
    }

    // ---- the clock
    private static Window? _clock;
    private static TextBlock? _time, _date;
    private static DispatcherTimer? _timer;
    private static string _last = "", _geo = "";
    private static int _dark = -1;
    private static bool _hidden;

    private static bool Opt(string key) => !Regex.IsMatch(Hands.Data.Cfg("Clock", key, "yes").Trim().ToLowerInvariant(), "^(no|off|0|false)$");

    private static WF.Screen MonitorOf()
    {
        var all = WF.Screen.AllScreens;
        if (int.TryParse(Hands.Data.Cfg("Clock", "Monitor", "main").Trim(), out var m) && m >= 1 && m <= all.Length)
            return all[m - 1];
        return WF.Screen.PrimaryScreen ?? all[0];
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] private static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint flags);

    private static void ClockStart()
    {
        if (_clock is not null)
            return;
        _time = new TextBlock { FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, FontFamily = new FontFamily("Segoe UI") };
        _date = new TextBlock { FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, FontFamily = new FontFamily("Segoe UI") };
        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        panel.Children.Add(_time);
        panel.Children.Add(_date);
        _clock = new Window
        {
            Title = "Watchlog clock", WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true,
            ShowActivated = false, Focusable = false, Content = panel, WindowStartupLocation = WindowStartupLocation.Manual, Left = -10000, Top = -10000,
            Width = 84, Height = 48,
        };
        _clock.SourceInitialized += (_, _) =>
        {
            var h = new WindowInteropHelper(_clock).Handle;
            // click-through (WS_EX_TRANSPARENT), no taskbar button (WS_EX_TOOLWINDOW), never takes focus (WS_EX_NOACTIVATE)
            SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x20 | 0x80 | 0x08000000);
        };
        _last = "";
        _geo = "";
        _dark = -1;
        _hidden = false;
        _clock.Show();
        Place(true);
        Tick();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
        Hands.Activity("Taskbar clock on (new app)");
    }

    private static void ClockStop()
    {
        _timer?.Stop();
        _timer = null;
        _clock?.Close();
        _clock = null;
    }

    private static bool TaskbarDark()
    {
        try
        {
            return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 1) is int v && v == 0;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Sizes and places the clock on the taskbar of its monitor (only when the screen or taskbar changed, unless forced).</summary>
    private static void Place(bool force)
    {
        if (_clock is null || _time is null || _date is null)
            return;
        var scr = MonitorOf();
        var b = scr.Bounds;
        var w = scr.WorkingArea;
        double s = VisualTreeHelper.GetDpi(_clock).DpiScaleX;
        int tbH = b.Bottom - w.Bottom;               // the taskbar's height when it's at the bottom
        if (tbH < 24 * s || tbH > 200 * s)
            tbH = (int)Math.Round(48 * s);           // hidden or elsewhere: a normal taskbar's height
        int.TryParse(Hands.Data.Cfg("Clock", "OffsetX", "0").Trim(), out var dx);
        int.TryParse(Hands.Data.Cfg("Clock", "OffsetY", "0").Trim(), out var dy);
        int dark = TaskbarDark() ? 1 : 0;
        bool date = Opt("Date");
        var geo = string.Join(",", scr.DeviceName, b.Left, b.Bottom, tbH, dx, dy, s, date, Opt("Seconds"));
        if (!force && geo == _geo && dark == _dark)
            return;
        _geo = geo;
        if (dark != _dark)
        {
            _dark = dark;
            var fg = dark == 1 ? Brushes.White : Brushes.Black;
            _clock.Background = new SolidColorBrush(dark == 1 ? Color.FromRgb(0x1C, 0x1C, 0x1C) : Color.FromRgb(0xEE, 0xEE, 0xEE));
            _time.Foreground = fg;
            _date.Foreground = fg;
        }
        _date.Visibility = date ? Visibility.Visible : Visibility.Collapsed;
        int wPx = (int)Math.Round(84 * s);
        var h = new WindowInteropHelper(_clock).Handle;
        // physical pixels, HWND_TOPMOST, no activate
        SetWindowPos(h, new IntPtr(-1), b.Left + (int)Math.Round(6 * s) + dx, b.Bottom - tbH + dy, wPx, tbH, 0x0010 | 0x0040);
        _clock.Width = 84;
        _clock.Height = tbH / s;
    }

    private static bool FullScreenOnClockMonitor()
    {
        var a = Native.GetForegroundWindow();
        if (a == IntPtr.Zero)
            return false;
        var cls = Win.Class(a);
        if (cls is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")
            return false;
        var b = MonitorOf().Bounds;
        var (x, y, w, h) = Win.Rect(a);
        return x <= b.Left && y <= b.Top && x + w >= b.Right && y + h >= b.Bottom;
    }

    private static void Tick()
    {
        if (_clock is null || _time is null || _date is null)
            return;
        var now = DateTime.Now.ToString(Opt("Seconds") ? "HH:mm:ss" : "HH:mm");
        if (now == _last)
            return;
        _last = now;
        _time.Text = now;
        if (Opt("Date"))
            _date.Text = DateTime.Now.ToString("ddd MMM d", System.Globalization.CultureInfo.CurrentCulture);
        // every 5 seconds: has the screen, taskbar or light/dark changed?
        if (!_hidden && DateTime.Now.Second % 5 == 0)
            Place(false);
        // a full-screen window on this monitor hides it, like the taskbar
        bool full = FullScreenOnClockMonitor();
        if (full != _hidden)
        {
            _hidden = full;
            if (full)
                _clock.Hide();
            else
            {
                _clock.Show();
                Place(true);
            }
        }
        // back on top of the taskbar (clicking the taskbar raises it over us)
        if (!full)
            SetWindowPos(new WindowInteropHelper(_clock).Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
    }

    // ---- hide the taskbar window previews
    private delegate void WinEventProc(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);
    [DllImport("user32.dll")] private static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEventProc proc, uint pid, uint tid, uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Pt p);
    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Pt p);
    [StructLayout(LayoutKind.Sequential)] private struct Pt { public int X, Y; }

    private static IntPtr _hook;
    private static WinEventProc? _proc;          // kept so it isn't collected while Windows holds it
    private static readonly HashSet<string> Seen = new(StringComparer.OrdinalIgnoreCase);

    private static HashSet<string> PreviewClasses() =>
        new(Hands.Data.Cfg("Taskbar", "PreviewClasses", "TaskListThumbnailWnd").Split('|').Select(c => c.Trim()).Where(c => c != ""), StringComparer.OrdinalIgnoreCase);

    private static void PreviewStart()
    {
        if (_hook != IntPtr.Zero)
            return;
        _proc = OnEvent;
        // EVENT_OBJECT_SHOW (0x8002), out of context (0), not for our own windows (2)
        _hook = SetWinEventHook(0x8002, 0x8002, IntPtr.Zero, _proc, 0, 0, 0x0002);
        if (_hook == IntPtr.Zero)
        {
            _proc = null;
            Hands.Activity("Hide taskbar previews: Windows refused the window watcher, so previews aren't hidden (new app)");
            return;
        }
        var n = PreviewClasses().Count;
        Hands.Activity("Hide taskbar previews on (" + n + " window type" + (n == 1 ? "" : "s") + ") (new app)");
    }

    private static void PreviewStop()
    {
        if (_hook != IntPtr.Zero)
            UnhookWinEvent(_hook);
        _hook = IntPtr.Zero;
        _proc = null;
    }

    private static void OnEvent(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
    {
        if (idObject != 0 || hwnd == IntPtr.Zero)
            return;
        try
        {
            var cls = Win.Class(hwnd);
            if (PreviewClasses().Contains(cls))
            {
                ShowWindow(hwnd, 0);      // SW_HIDE
                return;
            }
            // anything else explorer shows while the mouse is on the taskbar: note its class once
            if (Seen.Contains(cls) || !Hands.ExeOf(hwnd).Equals("explorer.exe", StringComparison.OrdinalIgnoreCase))
                return;
            GetCursorPos(out var p);
            var ucls = Win.Class(WindowFromPoint(p));
            if (ucls is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" || ucls == cls)
            {
                Seen.Add(cls);
                Hands.Activity("Taskbar pop-up seen: class " + cls + " (if this was the preview, add it to settings.ini [Taskbar] PreviewClasses=) (new app)");
            }
        }
        catch (Exception) { }
    }
}
