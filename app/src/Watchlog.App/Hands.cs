using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>ini files through Windows' own profile functions, exactly what AutoHotkey's IniRead / IniWrite use.</summary>
public sealed class WinIniStore : IIniStore
{
    public static readonly WinIniStore Instance = new();

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern uint GetPrivateProfileString(string section, string key, string def, StringBuilder ret, uint size, string file);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool WritePrivateProfileString(string section, string? key, string? value, string file);

    public string Read(string file, string section, string key, string fallback = "")
    {
        if (!File.Exists(file))
            return fallback;
        var sb = new StringBuilder(65536);
        GetPrivateProfileString(section, key, "\u0001", sb, (uint)sb.Capacity, file);
        var v = sb.ToString();
        return v == "\u0001" ? fallback : v;
    }

    public void Write(string file, string section, string key, string value)
    {
        var dir = Path.GetDirectoryName(file);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        if (!WritePrivateProfileString(section, key, value, file))
            Hands.Activity("Couldn't save " + section + " " + key + " in " + Path.GetFileName(file));
    }

    /// <summary>Takes one key out of a file (the way Watchlog's IniDelete does).</summary>
    public void DeleteKey(string file, string section, string key)
    {
        if (File.Exists(file))
            WritePrivateProfileString(section, key, null, file);
    }

    public void DeleteSection(string file, string section)
    {
        if (File.Exists(file))
            WritePrivateProfileString(section, null, null, file);
    }
}

/// <summary>
/// Everything that types into or clicks in another program: paste, keys,
/// mouse clicks, finding windows. Kept in one place so it is easy to check.
/// </summary>
internal static class Hands
{
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int cmd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder s, int max);
    [DllImport("user32.dll")] private static extern int GetWindowTextLength(IntPtr hWnd);
    private delegate bool EnumProc(IntPtr hWnd, IntPtr l);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc f, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr hWnd, out RECT r);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr hWnd, ref POINT p);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(POINT p, uint flags);
    [DllImport("user32.dll")] private static extern uint GetDpiForSystem();
    [DllImport("user32.dll")] private static extern void mouse_event(uint flags, int dx, int dy, uint data, IntPtr extra);
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint a, uint b, bool attach);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern bool BringWindowToTop(IntPtr hWnd);

    public static AppData Data = AppData.Load();

    public static void Activity(string what)
    {
        try
        {
            var dir = Data.Paths.Data;
            Directory.CreateDirectory(dir);
            JournalWriter.Append(Path.Combine(dir, "activity.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + what + "\n");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    // ---- speed (tray > iTrak > Speed in Watchlog) ----
    public static string SpeedLevel()
    {
        var v = Data.Cfg("Speed", "Level", "fast").Trim().ToLowerInvariant();
        return v is "normal" or "fast" or "fastest" ? v : "fast";
    }

    public static double SpeedFactor() => SpeedLevel() switch { "normal" => 1.0, "fastest" => 0.4, _ => 0.6 };

    public static void SpeedWait(int ms, int floor = 10) => Thread.Sleep(Math.Max(floor, (int)Math.Round(ms * SpeedFactor())));

    public static int SpeedMs(string sec, string key, int def, int floor = 10)
    {
        var v = Data.Cfg(sec, key, "").Trim();
        if (int.TryParse(v, out var n) && n >= 0)
            return n;
        return Math.Max(floor, (int)Math.Round(def * SpeedFactor()));
    }

    public static (int Delay, int Press) TypeDelays()
    {
        var lv = SpeedLevel();
        int delay = lv == "normal" ? 20 : lv == "fastest" ? 8 : 12;
        int press = lv == "normal" ? 10 : lv == "fastest" ? 4 : 6;
        if (int.TryParse(Data.Cfg("Speed", "TypeDelay", "").Trim(), out var d) && d >= 0) delay = d;
        if (int.TryParse(Data.Cfg("Speed", "TypePress", "").Trim(), out var p) && p >= 0) press = p;
        return (delay, press);
    }

    // ---- windows ----
    public static string ExeOf(IntPtr hwnd)
    {
        try
        {
            GetWindowThreadProcessId(hwnd, out var pid);
            using var p = Process.GetProcessById((int)pid);
            return p.ProcessName + ".exe";
        }
        catch (ArgumentException) { return ""; }
        catch (InvalidOperationException) { return ""; }
        catch (System.ComponentModel.Win32Exception) { return ""; }
    }

    public static bool IsCitrix(IntPtr hwnd) => hwnd != IntPtr.Zero && ExeOf(hwnd).Equals("wfica32.exe", StringComparison.OrdinalIgnoreCase);

    public static string TitleOf(IntPtr hwnd)
    {
        int n = GetWindowTextLength(hwnd);
        var sb = new StringBuilder(n + 1);
        GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    /// <summary>
    /// Visible windows matching an AutoHotkey style spec like
    /// "iTrak ahk_exe wfica32.exe" (title contains the text, case matters,
    /// and the program), front to back.
    /// </summary>
    public static List<IntPtr> Windows(string spec)
    {
        string title = spec, exe = "";
        int i = spec.IndexOf("ahk_exe", StringComparison.OrdinalIgnoreCase);
        if (i >= 0)
        {
            title = spec[..i].Trim();
            exe = spec[(i + 7)..].Trim();
        }
        var list = new List<IntPtr>();
        EnumWindows((h, _) =>
        {
            if (!IsWindowVisible(h))
                return true;
            if (title != "" && !TitleOf(h).Contains(title, StringComparison.Ordinal))
                return true;
            if (exe != "" && !ExeOf(h).Equals(exe, StringComparison.OrdinalIgnoreCase))
                return true;
            list.Add(h);
            return true;
        }, IntPtr.Zero);
        return list;
    }

    /// <summary>Brings a window to the front and waits for it (up to the timeout). True when it got there.</summary>
    public static bool Activate(IntPtr hwnd, int timeoutMs = 2000)
    {
        if (hwnd == IntPtr.Zero || !Native.IsWindow(hwnd))
            return false;
        if (IsIconic(hwnd))
            ShowWindow(hwnd, 9);
        var deadline = Environment.TickCount64 + timeoutMs;
        do
        {
            if (Native.GetForegroundWindow() == hwnd)
                return true;
            uint fore = GetWindowThreadProcessId(Native.GetForegroundWindow(), out _);
            uint me = GetCurrentThreadId();
            if (fore != me)
                AttachThreadInput(me, fore, true);
            BringWindowToTop(hwnd);
            Native.SetForegroundWindow(hwnd);
            if (fore != me)
                AttachThreadInput(me, fore, false);
            Thread.Sleep(30);
        }
        while (Environment.TickCount64 < deadline);
        return Native.GetForegroundWindow() == hwnd;
    }

    /// <summary>Puts the keyboard back in the window you were typing in, with Citrix's extra moment. (ReturnTo)</summary>
    public static bool ReturnTo(IntPtr hwnd)
    {
        bool ok = Activate(hwnd, 2000);
        if (IsCitrix(Native.GetForegroundWindow()))
            SpeedWait(400, 150);
        else
            Thread.Sleep(50);
        return ok;
    }

    /// <summary>Where the inside of a window is on the screen.</summary>
    public static (int X, int Y, int W, int H) Client(IntPtr hwnd)
    {
        GetClientRect(hwnd, out var r);
        var p = new POINT();
        ClientToScreen(hwnd, ref p);
        return (p.X, p.Y, r.Right - r.Left, r.Bottom - r.Top);
    }

    /// <summary>
    /// Where a spot taught inside a window (tx, ty when it was w0 x h0) is on
    /// the screen now. Spots in the right or bottom half follow that edge.
    /// False when it falls outside the window. (ITrakSpot)
    /// </summary>
    public static bool Spot(IntPtr hwnd, int tx, int ty, int w0, int h0, out int x, out int y)
    {
        var (cx, cy, cw, ch) = Client(hwnd);
        if (tx > w0 / 2)
            tx = cw - (w0 - tx);
        if (ty > h0 / 2)
            ty = ch - (h0 - ty);
        x = cx + tx;
        y = cy + ty;
        return tx >= 0 && ty >= 0 && tx < cw && ty < ch;
    }

    public static bool OnScreen(int x, int y) => MonitorFromPoint(new POINT { X = x, Y = y }, 0) != IntPtr.Zero;

    public static int ScreenDpi() => (int)GetDpiForSystem();

    public static (int X, int Y) Mouse()
    {
        GetCursorPos(out var p);
        return (p.X, p.Y);
    }

    public static void MoveMouse(int x, int y) => SetCursorPos(x, y);

    public static void ClickAt(int x, int y)
    {
        SetCursorPos(x, y);
        SpeedWait(60, 20);
        mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
        mouse_event(0x0004, 0, 0, 0, IntPtr.Zero);
    }

    [StructLayout(LayoutKind.Sequential)] private struct LASTINPUTINFO { public uint Size; public uint Time; }
    [DllImport("user32.dll")] private static extern bool GetLastInputInfo(ref LASTINPUTINFO i);

    /// <summary>How long since the keyboard or mouse was last used (A_TimeIdlePhysical).</summary>
    public static long IdleMs()
    {
        var i = new LASTINPUTINFO { Size = (uint)Marshal.SizeOf<LASTINPUTINFO>() };
        return GetLastInputInfo(ref i) ? (uint)Environment.TickCount - i.Time : 0;
    }

    [DllImport("user32.dll")] private static extern short GetKeyState(int vk);
    public static short CapsState() => GetKeyState(0x14);

    public static void LeftDown() => mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
    public static void LeftUp() => mouse_event(0x0004, 0, 0, 0, IntPtr.Zero);

    public static bool KeyDown(int vk) => (Native.GetAsyncKeyState(vk) & 0x8000) != 0;

    /// <summary>Waits (at most ms) for Ctrl, Alt and Shift to be let go.</summary>
    public static void WaitModifiers(int ms)
    {
        var until = Environment.TickCount64 + ms;
        while (Environment.TickCount64 < until && (KeyDown(0x11) || KeyDown(0x12) || KeyDown(0x10)))
            Thread.Sleep(10);
    }

    /// <summary>Shift still down after Shift+Enter: let go first (at most 400 ms), or the paste becomes Ctrl+Shift+V.</summary>
    public static void WaitShiftUp()
    {
        var until = Environment.TickCount64 + 400;
        while (Environment.TickCount64 < until && KeyDown(0x10))
            Thread.Sleep(10);
    }

    // ---- clipboard ----
    /// <summary>The log the app last left on the clipboard (so "clip" boxes don't read it back).</summary>
    public static string LeftOnClip = "";

    public static string ClipText()
    {
        for (int i = 0; i < 5; i++)
        {
            try
            {
                return Clipboard.ContainsText() ? Clipboard.GetText() : "";
            }
            catch (COMException) { Thread.Sleep(30); }
            catch (ExternalException) { Thread.Sleep(30); }
        }
        return "";
    }

    /// <summary>What you copied, for clip and fromcopy boxes; a log the app left there doesn't count. (CopiedText)</summary>
    public static string CopiedText()
    {
        var text = ClipText();
        if (LeftOnClip != "" && text.Replace("\r\n", "\n").Trim() == LeftOnClip.Replace("\r\n", "\n").Trim())
            return "";
        return text;
    }

    private static bool SetClip(Func<bool> set)
    {
        for (int i = 0; i < 10; i++)
        {
            try
            {
                return set();
            }
            catch (COMException) { Thread.Sleep(40); }
            catch (ExternalException) { Thread.Sleep(40); }
        }
        return false;
    }

    public static string Crlf(string text) => text.Replace("\r\n", "\n").Replace("\n", "\r\n");

    /// <summary>
    /// Pastes text where the keyboard is (Paste in Watchlog). Into Citrix the
    /// log stays on the clipboard and the old clipboard isn't touched (a
    /// swap right after a paste can leave Citrix's clipboard stuck);
    /// elsewhere your clipboard is put back after the paste, unless keep.
    /// </summary>
    public static void Paste(string text, bool keep = false)
    {
        text = Crlf(text);
        bool citrix = IsCitrix(Native.GetForegroundWindow());
        if (citrix)
            keep = true;
        IDataObject? saved = null;
        if (!keep)
        {
            try
            {
                var cur = Clipboard.GetDataObject();
                if (cur is not null)
                {
                    var copy = new DataObject();
                    foreach (var fmt in cur.GetFormats(false))
                    {
                        try
                        {
                            var d = cur.GetData(fmt, false);
                            if (d is not null)
                                copy.SetData(fmt, d, false);
                        }
                        catch (COMException) { }
                        catch (ExternalException) { }
                    }
                    saved = copy;
                }
            }
            catch (COMException) { }
            catch (ExternalException) { }
        }
        SetClip(() => { Clipboard.SetDataObject(new DataObject(DataFormats.UnicodeText, text), true); return true; });
        if (keep)
            LeftOnClip = text;
        if (citrix)
            SpeedWait(300, 150);
        Native.PressChord(new Hotkey(Native.MOD_CONTROL, 0x56, "Ctrl+V"));
        if (keep)
            return;
        Thread.Sleep(150);
        if (saved is not null)
            SetClip(() => { Clipboard.SetDataObject(saved, true); return true; });
    }

    /// <summary>The window you were in isn't in front: the log goes on the clipboard instead. (KeepOnClip)</summary>
    public static void KeepOnClip(string text)
    {
        SetClip(() => { Clipboard.SetDataObject(new DataObject(DataFormats.UnicodeText, Crlf(text)), true); return true; });
        LeftOnClip = text;
        System.Media.SystemSounds.Beep.Play();
        Toast.Show("The window you were in isn't in front, so nothing was pasted.\nThe log is on the clipboard: click where it goes and press Ctrl+V.", 7000);
        Activity("Form log not pasted: the window it was started in wasn't in front (the log is on the clipboard)");
    }

    /// <summary>Types text key by key with the speed level's delays (what Citrix handles best). (EntryType)</summary>
    public static void TypeSlow(string text)
    {
        var (delay, press) = TypeDelays();
        Native.TypeText(text, delay, press);
    }
}
