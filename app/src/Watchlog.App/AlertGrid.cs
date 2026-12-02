using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// Alert Grid clear all (ClearAlerts in Watchlog v3.40.4): Ctrl+A on the alert
/// list, right-click, "Acknowledge as received", Submit, OK, then the clear
/// button for the acknowledged ones and the "no more alerts" step. Reads the
/// spots taught in alertgrid.ini (this PC, else the team copy for this screen
/// scaling). Fast on purpose: a dozen alerts can arrive in a second.
/// </summary>
internal static partial class AlertGrid
{
    [DllImport("user32.dll")] private static extern void mouse_event(uint flags, int dx, int dy, uint data, IntPtr extra);
    [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] private static extern void keybd_event(byte vk, byte scan, uint flags, IntPtr extra);

    private static AppData D => Hands.Data;
    private static WinIniStore Ini => WinIniStore.Instance;
    private static string File => Path.Combine(D.Paths.Data, "alertgrid.ini");
    private static readonly string[] Keys = { "RowX", "RowY", "MenuDX", "MenuDY", "SubmitX", "SubmitY", "OkX", "OkY", "ClearX", "ClearY", "NoMoreX", "NoMoreY", "NoMoreBox", "GridW", "GridH", "MenuLine", "Basis" };
    private static readonly Regex GridTitle = new(@"^Alert Grid \(");
    private static bool _busy;

    public static IntPtr Window() => Win.Of("javaw.exe", GridTitle).FirstOrDefault();

    private static string TeamFile()
    {
        var shared = D.Cfg("Templates", "Shared", "").Trim(' ', '\t', '"');
        if (shared == "")
            return "";
        var dir = Path.GetDirectoryName(shared);
        return string.IsNullOrEmpty(dir) ? "" : Path.Combine(dir, "alertgrid.ini");
    }

    private static string TeamSection => "Clicks-" + Hands.ScreenDpi();

    /// <summary>"here", "team" or "" (not taught).</summary>
    public static string Taught()
    {
        if (System.IO.File.Exists(File) && Ini.Read(File, "Clicks", "RowX", "") != "")
            return "here";
        var t = TeamFile();
        if (t != "" && System.IO.File.Exists(t) && Ini.Read(t, TeamSection, "RowX", "") != "")
            return "team";
        return "";
    }

    private static Dictionary<string, string>? Load()
    {
        var src = Taught();
        if (src == "")
            return null;
        var f = src == "here" ? File : TeamFile();
        var sec = src == "here" ? "Clicks" : TeamSection;
        var c = new Dictionary<string, string> { ["Src"] = src };
        foreach (var k in Keys)
            c[k] = Ini.Read(f, sec, k, "").Trim();
        if (src == "team" && System.IO.File.Exists(File) && Ini.Read(File, "Clicks", "MenuLine", "").Trim() is { Length: > 0 } own)
            c["MenuLine"] = own;
        foreach (var k in new[] { "RowX", "RowY", "MenuDX", "MenuDY", "SubmitX", "SubmitY" })
            if (!int.TryParse(c[k], out _))
                return null;
        return c;
    }

    private static int I(Dictionary<string, string> c, string k) => int.Parse(c[k]);
    private static bool Has(Dictionary<string, string> c, string kx, string ky) => int.TryParse(c[kx], out _) && int.TryParse(c[ky], out _);

    /// <summary>Where a taught spot is on the screen now. Spots in the right/bottom half follow that edge (not the rows: topLeft).</summary>
    private static bool Spot(Dictionary<string, string> c, IntPtr grid, string kx, string ky, bool topLeft, out int x, out int y)
    {
        int tx = I(c, kx), ty = I(c, ky);
        if (c["Basis"] != "client")
        {
            var r = Win.Rect(grid);
            x = r.X + tx;
            y = r.Y + ty;
            return tx >= 0 && ty >= 0 && tx < r.W && ty < r.H;
        }
        var (cx, cy, cw, ch) = Hands.Client(grid);
        int w0 = int.TryParse(c["GridW"], out var gw) ? gw : cw;
        int h0 = int.TryParse(c["GridH"], out var gh) ? gh : ch;
        if (!topLeft && tx > w0 / 2)
            tx = cw - (w0 - tx);
        if (!topLeft && ty > h0 / 2)
            ty = ch - (h0 - ty);
        x = cx + tx;
        y = cy + ty;
        return tx >= 0 && ty >= 0 && tx < cw && ty < ch;
    }

    /// <summary>Java opens a right-click menu upward when it doesn't fit above the taskbar.</summary>
    private static bool MenuFlips(int x, int y, int dy)
    {
        if (Win.WorkAreaAt(x, y) is { } w)
            return y + dy + 60 > w.B;
        return false;
    }

    private static void Click(int x, int y, bool right = false)
    {
        SetCursorPos(x, y);
        mouse_event(right ? 0x0008u : 0x0002u, 0, 0, 0, IntPtr.Zero);
        mouse_event(right ? 0x0010u : 0x0004u, 0, 0, 0, IntPtr.Zero);
    }

    /// <summary>Ctrl+A held long enough for Java to see it.</summary>
    private static void SelectAll()
    {
        keybd_event(0x11, 0, 0, IntPtr.Zero);
        Thread.Sleep(5);
        keybd_event(0x41, 0, 0, IntPtr.Zero);
        Thread.Sleep(10);
        keybd_event(0x41, 0, 2, IntPtr.Zero);
        Thread.Sleep(5);
        keybd_event(0x11, 0, 2, IntPtr.Zero);
    }

    private static string Column(int x, int y, int bottom)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var off in new[] { 12, 24, 40, 80, 140 })
            if (y + off < bottom - 8)
                sb.Append(Win.Pixel(x, y + off)).Append(',');
        return sb.ToString();
    }

    private static bool Plain(string col)
    {
        string first = "";
        foreach (var p in col.Split(','))
        {
            if (p == "")
                continue;
            if (first == "")
                first = p;
            else if (p != first)
                return false;
        }
        return true;
    }

    private static bool Front(IntPtr grid)
    {
        if (Native.GetForegroundWindow() == grid)
            return true;
        for (int i = 0; i < 4; i++)
        {
            Hands.Activate(grid, 500);
            if (Native.GetForegroundWindow() == grid)
                return true;
        }
        return false;
    }

    private static IntPtr Dialog(string exact, int ms) =>
        Win.Wait(() => Win.Of("javaw.exe").FirstOrDefault(h => Win.Title(h) == exact), ms, 20);

    /// <summary>Clears the acknowledged alerts: the little button, then the "no more alerts" box or button. True when the button was clicked.</summary>
    private static bool ClearAcked(Dictionary<string, string> c, IntPtr grid, int gap, bool noMore = true)
    {
        bool clicked = false;
        if (Has(c, "ClearX", "ClearY") && Win.Exists(grid))
        {
            Hands.Activate(grid, 2000);
            if (Spot(c, grid, "ClearX", "ClearY", false, out var bx, out var by))
            {
                Click(bx, by);
                clicked = true;
                Thread.Sleep(gap);
            }
            else
                Hands.Activity("Alert Grid: the clear-acknowledged button spot is outside the window now (skipped it)");
        }
        if (noMore && Has(c, "NoMoreX", "NoMoreY"))
        {
            if (c["NoMoreBox"] != "")
            {
                var nb = Win.Wait(() => Win.Of("javaw.exe").FirstOrDefault(h => Win.Title(h) == c["NoMoreBox"]), 2000, 20);
                if (nb != IntPtr.Zero)
                {
                    Hands.Activate(nb, 1000);
                    var r = Win.Rect(nb);
                    Click(r.X + I(c, "NoMoreX"), r.Y + I(c, "NoMoreY"));
                    Win.WaitClose(nb, 1000);
                }
            }
            else if (Win.Exists(grid) && Spot(c, grid, "NoMoreX", "NoMoreY", false, out var nmx, out var nmy))
            {
                Thread.Sleep(Math.Max(gap * 4, 250));
                Click(nmx, nmy);
                Thread.Sleep(gap);
            }
        }
        return clicked;
    }

    /// <summary>Clear all the alerts. Runs on the hands thread.</summary>
    public static void Clear()
    {
        if (_busy)
            return;
        _busy = true;
        try { ClearRun(); }
        finally { _busy = false; }
    }

    private static void ClearRun()
    {
        if (Taught() == "")
        {
            Toast.Box("Alert Grid clicks haven't been taught on this PC yet (and the team folder has none for this screen).\n\nTeach it once: tray > Alert Grid > Teach the clicks (" + Hotkeys.LabelOf("alertteach") + ") and follow the steps.", "Clear alerts");
            return;
        }
        var grid = Window();
        if (grid == IntPtr.Zero)
        {
            Toast.Show("Alert Grid isn't open.", 2000);
            return;
        }
        var c = Load();
        if (c is null)
        {
            Toast.Box("The taught Alert Grid clicks can't be read. Teach them again.", "Clear alerts");
            return;
        }
        int dy = I(c, "MenuDY"), dx = I(c, "MenuDX"), subx = I(c, "SubmitX"), suby = I(c, "SubmitY");
        int okx = int.TryParse(c["OkX"], out var ox0) ? ox0 : int.MinValue, oky = int.TryParse(c["OkY"], out var oy0) ? oy0 : int.MinValue;
        int line = int.TryParse(c["MenuLine"], out var ml) && ml > 0 ? ml : 0;
        // let go of Ctrl/Alt/Shift first (at most 250 ms)
        var held = Environment.TickCount64 + 250;
        while (Environment.TickCount64 < held && (Hands.KeyDown(0x11) || Hands.KeyDown(0x12) || Hands.KeyDown(0x10)))
            Thread.Sleep(5);
        var prev = Native.GetForegroundWindow();
        var (mx0, my0) = Hands.Mouse();
        if (Win.Minimized(grid))
            Win.Restore(grid);
        Hands.Activate(grid, 2000);
        if (Native.GetForegroundWindow() != grid)
        {
            Toast.Show("Couldn't bring Alert Grid to the front.", 2500);
            return;
        }
        if (!Spot(c, grid, "RowX", "RowY", true, out var px, out var py))
        {
            Toast.Show("Alert Grid is too small for the taught spot. Make it bigger, or teach the clicks again.", 3500);
            Hands.Activity("Alert Grid: not cleared (window smaller than the taught row spot)");
            Back(prev, grid);
            return;
        }
        if (!Hands.OnScreen(px, py))
        {
            Toast.Show("Alert Grid's alert list is off the screen. Drag Alert Grid back onto the screen.", 3500);
            Hands.Activity("Alert Grid: not cleared (alert list off the screen)");
            Back(prev, grid);
            return;
        }
        var (_, cy0, _, ch0) = Hands.Client(grid);
        int bottom = cy0 + ch0;
        bool useKeys = line > 0 && MenuFlips(px, py, dy), keysUsed = false, ackedFirst = false, done = false, checkedList = false, lostFront = false;
        int gap = int.TryParse(D.Cfg("AlertGrid", "Pause", "40").Trim(), out var g0) ? g0 : 40;
        int selWait = int.TryParse(D.Cfg("AlertGrid", "SelectWait", "120").Trim(), out var s0) ? s0 : 120;
        int attempts = 0;
        while (!done && attempts < 3)
        {
            attempts++;
            if (!Front(grid))
            {
                lostFront = true;
                break;
            }
            Click(px, py);
            Thread.Sleep(gap);
            var before = Column(px, py, bottom);
            SelectAll();
            bool lone = Plain(before);
            var stop = Environment.TickCount64 + (lone ? Math.Min(selWait, 40) : selWait);
            var again = lone ? 0 : Environment.TickCount64 + selWait / 2;
            checkedList = false;
            while (Environment.TickCount64 < stop)
            {
                Thread.Sleep(3);
                if (Column(px, py, bottom) != before)
                {
                    checkedList = true;
                    break;
                }
                if (again != 0 && Environment.TickCount64 >= again)
                {
                    SelectAll();
                    again = 0;
                }
            }
            if (!Front(grid))
            {
                lostFront = true;
                break;
            }
            Click(px, py, right: true);
            Thread.Sleep(gap * 2);
            if (useKeys)
            {
                for (int i = 0; i < line; i++)
                {
                    Native.PressKey(0x28);
                    Thread.Sleep(25);
                }
                Native.PressKey(0x0D);
                keysUsed = true;
            }
            else
                Click(px + dx, py + dy);
            var dlg = Dialog("Acknowledge", 1500);
            if (dlg == IntPtr.Zero)
            {
                Native.PressKey(0x1B);
                // right-click only works on unacknowledged alerts: clear the acknowledged ones first (once), then go again
                if (!ackedFirst && Has(c, "ClearX", "ClearY"))
                {
                    ackedFirst = true;
                    if (Win.Exists(grid))
                        Hands.Activate(grid, 2000);
                    bool cleared = ClearAcked(c, grid, gap, false);
                    Hands.Activity("Alert Grid: the right-click menu didn't open, so the acknowledged alerts were cleared first" + (cleared ? "" : " (the clear button spot was outside the window)"));
                    if (cleared)
                    {
                        attempts--;
                        continue;
                    }
                }
                if (line > 0 && !useKeys)
                    useKeys = true;
                if (attempts == 3)
                    Toast.Show("Nothing to clear (or the menu didn't open).", 2500);
                continue;
            }
            var dr = Win.Rect(dlg);
            Click(dr.X + subx, dr.Y + suby);
            var ok = Dialog("Alert Grid", 3000);
            if (ok == IntPtr.Zero)
            {
                if (Win.Exists(dlg))
                {
                    Hands.Activate(dlg, 1000);
                    Native.PressKey(0x1B);
                    Win.WaitClose(dlg, 1000);
                }
                if (attempts == 3)
                    Toast.Show("The 'Acknowledgement Successful' box didn't show. Check Alert Grid.", 3500);
                continue;
            }
            Hands.Activate(ok, 1000);
            if (okx != int.MinValue && oky != int.MinValue)
            {
                var kr = Win.Rect(ok);
                Click(kr.X + okx, kr.Y + oky);
            }
            else
                Native.PressKey(0x0D);
            Win.WaitClose(ok, 2000);
            done = true;
            ClearAcked(c, grid, gap);
        }
        if (lostFront)
        {
            Toast.Show("Alert Grid lost the front, so the clear was stopped. Press it again.", 3500);
            Hands.Activity("Alert Grid: stopped, a window took the front before a click");
        }
        if (!done && ackedFirst)
        {
            ClearAcked(c, grid, gap);
            done = true;
        }
        if (done)
        {
            Toast.Show("Alerts cleared", 1000);
            Hands.Activity("Alert Grid: cleared all alerts" + (keysUsed ? " (picked the menu line with the arrow keys)" : "")
                + (c["Src"] == "team" ? " (team setup)" : "")
                + (checkedList ? "" : " (list didn't change colour after Ctrl+A: only one alert, or Ctrl+A missed)"));
            int ac = 5 + (Has(c, "ClearX", "ClearY") ? 1 : 0) + (Has(c, "NoMoreX", "NoMoreY") ? 1 : 0);
            Runner.Count("", 2, "Alert Grid clear", ac);
        }
        else
            Hands.Activity("Alert Grid: clear all didn't finish" + (line > 0 ? "" : " (no menu line set for the arrow keys)"));
        Hands.MoveMouse(mx0, my0);
        Back(prev, grid);
    }

    private static void Back(IntPtr prev, IntPtr grid)
    {
        if (prev != IntPtr.Zero && prev != grid && Win.Exists(prev))
            Hands.Activate(prev, 1000);
    }
}
