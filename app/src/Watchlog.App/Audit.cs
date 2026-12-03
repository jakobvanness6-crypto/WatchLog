using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// The Audit window fill (AuditFill in Watchlog v3.40.4): clicks the spots
/// taught in itrak.ini [Audit] and types Console #, Area Audited, Start, End
/// and the Remarks, then runs the taught Requested By route.
/// </summary>
internal static class Audit
{
    private static AppData D => Hands.Data;
    private static string ITrakFile => Path.Combine(D.Paths.Data, "itrak.ini");
    private static readonly string[] Fields = { "Detail", "Console", "Area", "Start", "End", "Remarks" };
    private static readonly Dictionary<string, string> Names = new()
    {
        ["Detail"] = "the Detail tab", ["Console"] = "Console #", ["Area"] = "Area Audited",
        ["Start"] = "Audit Start", ["End"] = "Audit End", ["Remarks"] = "Audit Remarks",
    };
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr h);

    /// <summary>The open Audit windows, front first ([ITrak] AuditWindow, a regex, default ^Audit - ).</summary>
    public static List<IntPtr> Wins()
    {
        var spec = D.Cfg("ITrak", "AuditWindow", "^Audit - ").Trim();
        Regex rx;
        try { rx = new Regex(spec); } catch (ArgumentException) { rx = new Regex("^Audit - "); }
        return Hands.Windows("ahk_exe wfica32.exe").Where(h => rx.IsMatch(Hands.TitleOf(h))).ToList();
    }

    private sealed record Spots(Dictionary<string, int> C, List<(int X, int Y, int N)> Route);

    /// <summary>True when the audit spots have been taught on this PC.</summary>
    public static bool IsTaught() => Load() is not null;

    private static Spots? Load()
    {
        var ini = WinIniStore.Instance;
        var c = new Dictionary<string, int>();
        foreach (var k in new[] { "W", "H" })
        {
            if (!int.TryParse(ini.Read(ITrakFile, "Audit", k, "").Trim(), out var v))
                return null;
            c[k] = v;
        }
        foreach (var k in Fields)
            foreach (var ax in new[] { "X", "Y" })
            {
                var raw = ini.Read(ITrakFile, "Audit", k + ax, "").Trim();
                if (k == "Start" && raw == "")
                    continue;
                if (!int.TryParse(raw, out var v))
                    return null;
                c[k + ax] = v;
            }
        var route = new List<(int, int, int)>();
        foreach (var p in ini.Read(ITrakFile, "Audit", "Route", "").Trim().Split(';'))
        {
            var a = p.Split(',');
            if (a.Length == 3 && int.TryParse(a[0], out var x) && int.TryParse(a[1], out var y) && int.TryParse(a[2], out var n))
                route.Add((x, y, n));
        }
        return new Spots(c, route);
    }

    /// <summary>"22:36" as today's date and time, moved a day when it's more than 12 hours away.</summary>
    public static DateTime? Stamp(string hhmm, DateTime now)
    {
        var m = Regex.Match(hhmm ?? "", @"^(\d{1,2}):(\d{2})$");
        if (!m.Success || int.Parse(m.Groups[1].Value) > 23 || int.Parse(m.Groups[2].Value) > 59)
            return null;
        var ts = now.Date.AddHours(int.Parse(m.Groups[1].Value)).AddMinutes(int.Parse(m.Groups[2].Value));
        var d = (int)(ts - now).TotalHours;
        if (d < -12)
            ts = ts.AddDays(1);
        else if (d > 12)
            ts = ts.AddDays(-1);
        return ts;
    }

    /// <summary>An AutoHotkey FormatTime code as .NET writes it (a lone letter needs a %).</summary>
    private static string Fmt(DateTime ts, string code) =>
        ts.ToString(code.Length == 1 ? "%" + code : code, CultureInfo.InvariantCulture);

    /// <summary>"Pit 2" as iTrak's list writes it ([ITrak] AuditPitText, default Pit #{n}).</summary>
    public static string AreaText(string area, string fmt)
    {
        var m = Regex.Match(area, @"^Pit\s*#?\s*(\d+)$", RegexOptions.IgnoreCase);
        if (!m.Success)
            return area;
        return (fmt == "" ? "Pit #{n}" : fmt).Replace("{n}", m.Groups[1].Value);
    }

    private static string TypeTime(DateTime ts)
    {
        var shown = Fmt(ts, D.Cfg("ITrak", "AuditEndFormat", "MMM dd yyyy hh:mm:ss tt").Trim());
        var parts = D.Cfg("ITrak", "AuditTimeParts", "MM dd yyyy hh mm ss t").Trim();
        if (parts == "" || parts.Equals("off", StringComparison.OrdinalIgnoreCase))
        {
            Native.PressChord(new Hotkey(Native.MOD_CONTROL, 0x41, "^a"));
            Thread.Sleep(60);
            Hands.TypeSlow(shown);
            return shown;
        }
        int gap = Hands.SpeedMs("ITrak", "AuditTimePause", 80, 30);
        var codes = Regex.Split(parts, @"\s+");
        for (int i = 0; i < codes.Length; i++)
        {
            for (int k = 0; k < 8; k++)
                Native.PressKey(0x25);
            Thread.Sleep(gap);
            if (i > 0)
            {
                for (int k = 0; k < i; k++)
                    Native.PressKey(0x27);
                Thread.Sleep(gap);
            }
            Hands.TypeSlow(Fmt(ts, codes[i]));
            Thread.Sleep(gap);
        }
        return shown;
    }

    /// <summary>Fills the Audit window. False (so the wording is pasted instead) when no Audit window is open or the spots aren't taught. Runs on the hands thread.</summary>
    public static bool Fill(string title, string syn, string area, string console, string endTime, string startTime, long startedAt)
    {
        var sp = Load();
        if (sp is null)
        {
            Toast.Show("The audit spots aren't taught on this PC yet (tray > iTrak > Teach the audit spots). The wording was pasted instead.", 6000);
            return false;
        }
        var act = Native.GetForegroundWindow();
        var wins = Wins();
        var win = wins.Contains(act) ? act : wins.FirstOrDefault();
        if (win == IntPtr.Zero)
        {
            Toast.Show("No Audit window is open, so the wording was pasted instead. Open the audit first, then type the code word.", 6000);
            return false;
        }
        Hands.WaitModifiers(400);
        if (!Hands.Activate(win, 3000))
        {
            Toast.Show("Couldn't bring the Audit window to the front. Nothing was filled in.", 4000);
            return true;
        }
        Hands.SpeedWait(200, 80);
        var now = DateTime.Now;
        var endTs = Stamp(endTime, now);
        var startTs = Stamp(startTime, now);
        if (startTs is { } st)
            endTs = st.AddMinutes(Runner.AuditMinutes());
        var vals = new Dictionary<string, string>
        {
            ["Detail"] = "tab", ["Console"] = console, ["Area"] = area,
            ["Start"] = startTs is null ? "" : "x", ["End"] = endTs is null ? "" : "x", ["Remarks"] = syn,
        };
        if (startTs is not null && !sp.C.ContainsKey("StartX"))
        {
            vals["Start"] = "";
            Hands.Activity("Audit: Start not typed (spot not taught yet)");
            Toast.Show("Audit Start wasn't typed: its spot isn't taught on this PC (tray > iTrak > Teach the audit Start spot).", 5000);
        }
        var shown = new Dictionary<string, string>();
        int pause = Hands.SpeedMs("ITrak", "Pause", 300, 80);
        var (ox, oy) = Hands.Mouse();
        int w0 = sp.C["W"], h0 = sp.C["H"];
        long keys = 0, clicks = 0;
        foreach (var k in Fields)
        {
            if (vals[k] == "" || !sp.C.ContainsKey(k + "X"))
                continue;
            if (!Hands.Spot(win, sp.C[k + "X"], sp.C[k + "Y"], w0, h0, out var x, out var y) || !Hands.OnScreen(x, y))
            {
                Toast.Show("The Audit window is too small for the " + Names[k] + " spot. Stopped.", 4000);
                Hands.Activity("Audit: stopped before " + k + " (spot outside the window)");
                return true;
            }
            if (Native.GetForegroundWindow() != win)
            {
                Toast.Show("iTrak lost the front. Stopped before " + Names[k] + ".", 3000);
                Hands.Activity("Audit: stopped before " + k + " (window lost the front)");
                return true;
            }
            Hands.ClickAt(x, y);
            clicks++;
            Thread.Sleep(pause);
            if (k == "Detail")
            {
                Thread.Sleep(Hands.SpeedMs("ITrak", "AuditTabWait", 500, 150));
                continue;
            }
            if (k == "Remarks")
            {
                Hands.Paste(vals[k], true);
                keys += vals[k].Length + 1;
            }
            else if (k == "Area")
            {
                var typed = AreaText(vals[k], D.Cfg("ITrak", "AuditPitText", "Pit #{n}").Trim());
                Native.PressChord(new Hotkey(Native.MOD_CONTROL, 0x41, "^a"));
                Thread.Sleep(60);
                Hands.TypeSlow(typed);
                Thread.Sleep(Hands.SpeedMs("ITrak", "AuditAreaWait", 800, 300));
                Native.PressKey(0x0D);
                Hands.Activity("Audit: Area Audited typed as " + typed);
                keys += 5;
            }
            else if (k is "Start" or "End")
            {
                shown[k] = TypeTime(k == "Start" ? startTs!.Value : endTs!.Value);
                Hands.Activity("Audit: " + k + " typed (" + shown[k] + ")");
                keys += shown[k].Length + 1;
            }
            else
            {
                Native.PressChord(new Hotkey(Native.MOD_CONTROL, 0x41, "^a"));
                Thread.Sleep(60);
                Hands.TypeSlow(vals[k]);
                keys += vals[k].Length + 1;
            }
            Hands.SpeedWait(150, 50);
        }
        // Requested By: the taught route of clicks (they can land in pop-up windows)
        if (sp.Route.Count > 0)
        {
            int rp = Hands.SpeedMs("ITrak", "AuditRoutePause", 500, 200);
            int dw = Hands.SpeedMs("ITrak", "AuditDoubleWait", 200, 80);
            int gap = int.TryParse(D.Cfg("ITrak", "AuditDoubleGap", "120").Trim(), out var g) ? g : 120;
            var (cx, cy, _, _) = Hands.Client(win);
            for (int i = 0; i < sp.Route.Count; i++)
            {
                var p = sp.Route[i];
                int x = cx + p.X, y = cy + p.Y;
                if (!Hands.OnScreen(x, y))
                {
                    Toast.Show("Requested By click " + (i + 1) + " is off the screen. Stopped there.", 4000);
                    Hands.Activity("Audit: Requested By route stopped at click " + (i + 1) + " (off the screen)");
                    break;
                }
                Hands.MoveMouse(x, y);
                Hands.SpeedWait(150, 50);
                if (p.N == 2)
                {
                    Thread.Sleep(dw);
                    Hands.MoveMouse(x + 1, y);
                    Thread.Sleep(60);
                    Hands.MoveMouse(x, y);
                    Thread.Sleep(60);
                    for (int n = 0; n < 2; n++)
                    {
                        Hands.LeftDown();
                        Thread.Sleep(40);
                        Hands.LeftUp();
                        if (n == 0)
                            Thread.Sleep(gap);
                    }
                }
                else
                {
                    Hands.LeftDown();
                    Thread.Sleep(40);
                    Hands.LeftUp();
                }
                Hands.Activity("Audit: Requested By click " + (i + 1) + " (" + (p.N == 2 ? "double" : "single") + ")");
                clicks++;
                Thread.Sleep(rp);
            }
        }
        Hands.MoveMouse(ox, oy);
        Toast.Show("Audit filled in: check it, then Save.", 4000);
        Hands.Activity("Audit filled in (" + keys + " keystrokes and " + clicks + " clicks counted as saved; Requested By route " + sp.Route.Count + " clicks; speed " + Hands.SpeedLevel() + ")");
        Runner.Count("log", keys, title, clicks, startedAt);
        Runner.WriteJournal(title, "Console #: " + console + "\nArea Audited: " + area
            + (shown.TryGetValue("Start", out var s1) ? "\nAudit Start: " + s1 : "")
            + "\nAudit End: " + (shown.TryGetValue("End", out var s2) ? s2 : "")
            + "\nAudit Remarks: " + syn, keys);
        return true;
    }
}
