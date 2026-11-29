using System.IO;
using System.Text.RegularExpressions;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// Teach the iTrak spots (TeachITrakRun, TeachEntryFieldsRun, TeachSaveSpot, TeachIncidentRun, TeachAuditRun,
/// TeachAuditStart, ShareITrakSetup in Watchlog.ahk). Hover over the right spot in iTrak and press F8 (or
/// Ctrl+Alt+Shift+A); nothing is clicked for you. Spots are measured inside the window, kept in itrak.ini
/// (numbers only, this PC only), and shared through the team folder under this PC's screen scaling.
/// </summary>
internal static partial class ITrak
{
    /// <summary>Where the mouse is now, inside the window (false when it isn't over it).</summary>
    private static bool PointIn(IntPtr win, out int x, out int y)
    {
        var (mx, my) = Hands.Mouse();
        var (cx, cy, cw, ch) = Hands.Client(win);
        x = mx - cx;
        y = my - cy;
        return win != IntPtr.Zero && x >= 0 && y >= 0 && x < cw && y < ch;
    }

    private static void W(string section, string key, int v) => Ini.Write(ITrakFile, section, key, v.ToString());

    // ---- the New daily log click(s)
    public static void TeachClick() => Teach.Run("Teach iTrak", () =>
    {
        const string T = "Teach iTrak";
        var win = ITrakWin();
        if (win == IntPtr.Zero)
        {
            Teach.Box("Open iTrak first (the Daily Log window).", T, true);
            return;
        }
        bool two = Teach.Yes("Does opening a new daily log in iTrak take TWO clicks (a button, then a line in a menu that opens)?\n\nYes = two clicks\nNo = one click", T);
        if (!Teach.Yes($"This takes about a minute and you do it once on each PC (or once for the whole team, if you share it afterwards).\n\nAt {(two ? "two points" : "one point")} you hover the mouse over the right spot in iTrak and press F8, or Ctrl+Alt+Shift+A if F8 needs the Fn key (Ctrl+Alt+Esc cancels). Nothing is clicked for you while teaching.\n\nStart?", T))
            return;
        if (!Teach.Wait($"1 of {(two ? 2 : 1)}\nHover over the button that opens a new daily log in iTrak and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it yet)   (Ctrl+Alt+Esc cancels)"))
            return;
        win = ITrakWin();
        if (!PointIn(win, out var x1, out var y1))
        {
            Teach.Box("That spot isn't inside the iTrak window. Nothing saved. Try again.", T, true);
            return;
        }
        int x2 = 0, y2 = 0;
        if (two)
        {
            if (!Teach.Wait("2 of 2\nNow click that button, and when the menu is open hover over the line that starts the new daily log and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it yet)"))
                return;
            win = ITrakWin();
            if (!PointIn(win, out x2, out y2))
            {
                Teach.Box("That spot isn't inside the iTrak window. Nothing saved. Try again.", T, true);
                return;
            }
        }
        var (_, _, cw, ch) = Hands.Client(win);
        try
        {
            if (File.Exists(ITrakFile))
                File.Delete(ITrakFile);
            W("Clicks", "X1", x1);
            W("Clicks", "Y1", y1);
            if (two)
            {
                W("Clicks", "X2", x2);
                W("Clicks", "Y2", y2);
            }
            W("Clicks", "Clicks", two ? 2 : 1);
            W("Clicks", "W", cw);
            W("Clicks", "H", ch);
            W("Clicks", "DPI", Hands.ScreenDpi());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Teach.Box("Couldn't save the click to " + ITrakFile, T, true);
            return;
        }
        Hands.Activity($"iTrak: new daily log taught ({x1},{y1}{(two ? $"  then {x2},{y2}" : "")}  window {cw}x{ch}) (new app)");
        Teach.Box($"Saved. Now click {(two ? "that line" : "the button")} yourself to finish.\n\nFrom now on Ctrl+Alt+D opens a new daily log, wherever iTrak is. To share it with the team's other PCs: tray > iTrak > Share my setup with the team.", T);
    });

    public static void ShareSetup() => Teach.Run("Share iTrak setup", () =>
    {
        const string T = "Share iTrak setup";
        var f = TeamFile();
        if (f == "")
        {
            Teach.Box("There's no team folder set up (the team templates file in Settings), so there's nowhere to share it.", T, true);
            return;
        }
        if (!(File.Exists(ITrakFile) && Ini.Read(ITrakFile, "Clicks", "X1").Trim() != ""))
        {
            Teach.Box("iTrak isn't taught on this PC, so there's nothing of this PC's to share. Teach it first (Ctrl+Alt+Shift+I).", T, true);
            return;
        }
        int scale = (int)Math.Round(Hands.ScreenDpi() / 96.0 * 100);
        if (!Teach.Yes($"Share this PC's iTrak click with the team?\n\nIt goes in {f} for screens at {scale}% scaling. PCs that haven't been taught use it; a PC that has been taught keeps its own.\n\nOnly click positions are saved (numbers).", T))
            return;
        try
        {
            foreach (var k in new[] { "X1", "Y1", "X2", "Y2", "W", "H", "Clicks" })
            {
                var v = Ini.Read(ITrakFile, "Clicks", k, "").Trim();
                if (v != "")
                    Ini.Write(f, TeamSection, k, v);
                else
                    WinIniStore.Instance.DeleteKey(f, TeamSection, k);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Teach.Box("Couldn't write to the team folder:\n" + ex.Message + "\n\nIf OneDrive is syncing, try again in a moment.", T, true);
            return;
        }
        Hands.Activity($"iTrak: shared this PC's click with the team ({scale}% scaling) (new app)");
        Teach.Box("Shared. PCs that haven't been taught now use this click (once OneDrive has synced the team folder).\n\nThe iTrak window should be about the same size on those PCs (maximised is best).", T);
    });

    // ---- the daily log fields, and the Save button
    public static void TeachFields() => Teach.Run("Teach daily log fields", () =>
    {
        const string T = "Teach daily log fields";
        if (EntryWins().Count == 0)
        {
            Teach.Box("Open a new daily log in iTrak first, so the empty Daily Log Entry form is showing (its window title starts with Daily Log Entry), then run this again.", T, true);
            return;
        }
        if (!Teach.Yes("Leave the empty Daily Log Entry form showing.\n\nFor each of Location, Topic, Reference and Synopsis, hover the mouse over that box and press F8, or Ctrl+Alt+Shift+A if F8 needs the Fn key (Ctrl+Alt+Esc cancels). Nothing is clicked for you while teaching. The fifth spot is End Time's Now button.\n\nStart?", T))
            return;
        var pts = new Dictionary<string, (int X, int Y)>();
        int n = 0;
        foreach (var k in EntryFields)
        {
            n++;
            if (!Teach.Wait($"{n} of 5\nHover over the {k} box on the daily log and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it)   (Ctrl+Alt+Esc cancels)"))
                return;
            var win = EntryWins().FirstOrDefault();
            if (!PointIn(win, out var x, out var y))
            {
                Teach.Box("That spot isn't inside the Daily Log Entry window. Nothing saved. Try again.", T, true);
                return;
            }
            pts[k] = (x, y);
        }
        if (!Teach.Wait("5 of 5\nHover over End Time's  Now  button and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it)   (Ctrl+Alt+Esc cancels)"))
            return;
        var w5 = EntryWins().FirstOrDefault();
        if (!PointIn(w5, out var ex2, out var ey2))
        {
            Teach.Box("That spot isn't inside the Daily Log Entry window. Nothing saved. Try again.", T, true);
            return;
        }
        pts["EndNow"] = (ex2, ey2);
        var (_, _, cw, ch) = Hands.Client(w5);
        try
        {
            foreach (var k in EntryFields)
            {
                W("Fields", k + "X", pts[k].X);
                W("Fields", k + "Y", pts[k].Y);
            }
            W("Fields", "EndNowX", pts["EndNow"].X);
            W("Fields", "EndNowY", pts["EndNow"].Y);
            W("Fields", "W", cw);
            W("Fields", "H", ch);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Teach.Box("Couldn't save the spots to " + ITrakFile, T, true);
            return;
        }
        Hands.Activity($"iTrak: daily log fields taught (window {cw}x{ch}) (new app)");
        Teach.Box("Saved. Ctrl+Alt+F now fills in a full-entry log (add them to templates.txt as lines like  +Break = Surveillance | Duty | NA | Break ).\n\nThe form can open anywhere, but keep it the same size.", T);
    });

    public static void TeachSave() => Teach.Run("Teach the Save button", () =>
    {
        const string T = "Teach the Save button";
        if (LoadFields() is null)
        {
            Teach.Box("Teach the daily log fields first (" + Hotkeys.LabelOf("entryteach") + "), then this.", T, true);
            return;
        }
        if (EntryWins().Count == 0)
        {
            Teach.Box("Open a daily log in iTrak first, so the Daily Log Entry form is showing, then run this again.", T, true);
            return;
        }
        if (!Teach.Wait("Hover over the daily log's  Save  button and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it)   (Ctrl+Alt+Esc cancels)"))
            return;
        if (!PointIn(EntryWins().FirstOrDefault(), out var x, out var y))
        {
            Teach.Box("That spot isn't inside the Daily Log Entry window. Nothing saved. Try again.", T, true);
            return;
        }
        W("Fields", "SaveX", x);
        W("Fields", "SaveY", y);
        Hands.Activity($"iTrak: Save button taught ({x},{y}) (new app)");
        Teach.Box("Saved. With tray > iTrak > Save after fill switched on, a completely filled daily log is saved for you (2 seconds' warning, Esc stops it).", T);
    });

    // ---- the incident report spots
    private static readonly string[] IncidentKeys = { "Type", "Specific", "Category", "Risk", "Custom3", "Brief", "Secondary" };
    private static readonly Dictionary<string, string> IncidentLabels = new()
    {
        ["Type"] = "Incident Type", ["Specific"] = "Specific", ["Category"] = "Category", ["Risk"] = "Risk Classification",
        ["Custom3"] = "Custom 3", ["Brief"] = "Executive Brief", ["Secondary"] = "Secondary Operator",
    };

    public static void TeachIncident() => Teach.Run("Teach incident report spots", () =>
    {
        const string T = "Teach incident report spots";
        if (EntryWins().Count == 0)
        {
            Teach.Box("Open a daily log in iTrak first (the Daily Log Entry window with its Create Incident button), then run this again.", T, true);
            return;
        }
        if (!Teach.Yes("Two parts. First hover over the daily log's Create Incident button and press F8 (or Ctrl+Alt+Shift+A). Then you click Create Incident yourself, and in the empty Incident File you hover over each box Watchlog fills and press F8. Nothing is clicked or typed for you while teaching (Ctrl+Alt+Esc cancels).\n\nStart?", T))
            return;
        int total = IncidentKeys.Length + 1;
        if (!Teach.Wait($"1 of {total}\nHover over Create Incident on the daily log and press F8   (do NOT click it)   (Ctrl+Alt+Esc cancels)"))
            return;
        var h = Teach.WindowUnderMouse();
        var ents = EntryWins();
        var dl = ents.Contains(h) ? h : ents.FirstOrDefault();
        if (!PointIn(dl, out var cx0, out var cy0))
        {
            Teach.Box("That spot isn't inside the Daily Log Entry window. Nothing saved. Try again.", T, true);
            return;
        }
        var (_, _, dw, dh) = Hands.Client(dl);
        var before = Incidents.IncidentWins();
        Toast.Show("Now click Create Incident yourself. Waiting for the empty Incident File (2 minutes)...", 125000);
        IntPtr inc = IntPtr.Zero;
        var deadline = Environment.TickCount64 + 120000;
        while (inc == IntPtr.Zero && Environment.TickCount64 < deadline)
        {
            inc = Incidents.IncidentWins().FirstOrDefault(w => !before.Contains(w));
            if (inc == IntPtr.Zero)
                Thread.Sleep(200);
        }
        Toast.Hide();
        if (inc == IntPtr.Zero)
        {
            Teach.Box("No new Incident File window opened. Nothing saved. (If its title doesn't start with Incident File, set settings.ini [ITrak] IncidentWindow=.)", T, true);
            return;
        }
        Thread.Sleep(800);
        var pts = new Dictionary<string, (int X, int Y)>();
        int i = 1;
        foreach (var k in IncidentKeys)
        {
            i++;
            if (!Teach.Wait($"{i} of {total}\nHover over the {IncidentLabels[k]} box in the Incident File and press F8   (do NOT click it)   (Ctrl+Alt+Esc cancels)"))
                return;
            if (!PointIn(inc, out var x, out var y))
            {
                Teach.Box("That spot isn't inside the Incident File window. Nothing saved. Try again.", T, true);
                return;
            }
            pts[k] = (x, y);
        }
        var (_, _, iw, ih) = Hands.Client(inc);
        try
        {
            W("Incident", "CreateX", cx0);
            W("Incident", "CreateY", cy0);
            W("Incident", "DW", dw);
            W("Incident", "DH", dh);
            foreach (var k in IncidentKeys)
            {
                W("Incident", k + "X", pts[k].X);
                W("Incident", k + "Y", pts[k].Y);
            }
            W("Incident", "W", iw);
            W("Incident", "H", ih);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Teach.Box("Couldn't save the spots to " + ITrakFile, T, true);
            return;
        }
        Hands.Activity($"iTrak: incident report spots taught (daily log {dw}x{dh}, Incident File {iw}x{ih}) (new app)");
        Teach.Box($"Saved. With a daily log open, {Hotkeys.LabelOf("incident")} now opens and fills an incident report.\n\nYou can close this empty Incident File without saving. Keep the windows the same size they are now.", T);
    });

    // ---- the audit spots
    private static readonly string[] AuditKeys = { "Detail", "Console", "Area", "Start", "End", "Remarks" };
    private static readonly Dictionary<string, string> AuditLabels = new()
    {
        ["Detail"] = "the Detail tab (top left)", ["Console"] = "Console #", ["Area"] = "Area Audited drop-down", ["Start"] = "the time in Audit Start",
        ["End"] = "the time in Audit End", ["Remarks"] = "Audit Remarks",
    };

    private static IntPtr AuditWindowUnderMouse()
    {
        var h = Teach.WindowUnderMouse();
        var wins = Audit.Wins();
        return wins.Contains(h) ? h : wins.FirstOrDefault();
    }

    public static void TeachAuditStart() => Teach.Run("Teach the audit Start spot", () =>
    {
        const string T = "Teach the audit Start spot";
        if (!Ini.Read(ITrakFile, "Audit", "DetailX", "").Trim().Any())
        {
            Teach.Box("Teach the audit spots first (tray > iTrak > Teach the audit spots). That one includes Audit Start.", T, true);
            return;
        }
        if (Audit.Wins().Count == 0)
        {
            Teach.Box("Open a new audit in iTrak first (its window title starts with Audit -), on the Detail tab, then run this again.", T, true);
            return;
        }
        if (!Teach.Wait("Hover over the time in Audit Start and press F8   (do NOT click it)   (Ctrl+Alt+Esc cancels)"))
            return;
        if (!PointIn(AuditWindowUnderMouse(), out var x, out var y))
        {
            Teach.Box("That spot isn't inside the Audit window. Nothing saved. Try again.", T, true);
            return;
        }
        W("Audit", "StartX", x);
        W("Audit", "StartY", y);
        Hands.Activity("iTrak: audit Start spot taught (new app)");
        Teach.Box("Saved. ;audit now types Audit Start (the form's From) as well as Audit End, so the Duration is exactly 20:00.", T);
    });

    /// <summary>F8 = one click here (1), Shift+F8 = a double-click here (2), F9 = finished (3), Ctrl+Alt+Esc or 3 minutes = cancel (0).</summary>
    private static int RouteWait(string msg)
    {
        Toast.Show(msg, 190000);
        var until = Environment.TickCount64 + 2000;
        while ((Hands.KeyDown(0x77) || Hands.KeyDown(0x78)) && Environment.TickCount64 < until)
            Thread.Sleep(30);
        var stop = Environment.TickCount64 + 180000;
        int r = 0;
        while (Environment.TickCount64 < stop)
        {
            if (Hands.KeyDown(0x77))
            {
                r = Hands.KeyDown(0x10) ? 2 : 1;
                break;
            }
            if (Hands.KeyDown(0x78))
            {
                r = 3;
                break;
            }
            if (Hands.KeyDown(0x1B) && Hands.KeyDown(0x11) && Hands.KeyDown(0x12))
                break;
            Thread.Sleep(30);
        }
        Toast.Hide();
        until = Environment.TickCount64 + 2000;
        while ((Hands.KeyDown(0x77) || Hands.KeyDown(0x78)) && Environment.TickCount64 < until)
            Thread.Sleep(30);
        if (r == 0)
            Toast.Show("Teaching cancelled. Nothing saved.", 3000);
        return r;
    }

    public static void TeachAudit() => Teach.Run("Teach audit spots", () =>
    {
        const string T = "Teach audit spots";
        if (Audit.Wins().Count == 0)
        {
            Teach.Box("Open a new audit in iTrak first (its window title starts with Audit -), on the Detail tab, then run this again.", T, true);
            return;
        }
        if (!Teach.Yes("Two parts, on a new audit's Detail tab.\n\n1. Hover over the Detail tab (top left), Console #, the Area Audited drop-down (the box, not Add), the time in Audit Start, the time in Audit End, and Audit Remarks, pressing F8 over each. Nothing is clicked for you.\n\n2. Your route to put yourself in Requested By: before EACH click, hover over the spot and press F8 (Shift+F8 if it's a double-click), then do that click yourself. Press F9 when your name is in.\n\nCtrl+Alt+Esc cancels. Start?", T))
            return;
        var pts = new Dictionary<string, (int X, int Y)>();
        IntPtr win = IntPtr.Zero;
        int i = 0;
        foreach (var k in AuditKeys)
        {
            i++;
            if (!Teach.Wait($"Part 1:  {i} of {AuditKeys.Length}\nHover over {AuditLabels[k]} in the Audit window and press F8   (do NOT click it)   (Ctrl+Alt+Esc cancels)"))
                return;
            if (win == IntPtr.Zero)
                win = AuditWindowUnderMouse();
            if (!PointIn(win, out var x, out var y))
            {
                Teach.Box("That spot isn't inside the Audit window. Nothing saved. Try again.", T, true);
                return;
            }
            pts[k] = (x, y);
        }
        var (cx, cy, cw, ch) = Hands.Client(win);
        var route = new List<string>();
        int n = 0;
        while (true)
        {
            int r = RouteWait($"Part 2: Requested By, click {n + 1}\nHover over the next spot and press F8 (Shift+F8 = double-click), then click it yourself.\nPress F9 when your name is in Requested By.   (Ctrl+Alt+Esc cancels)");
            if (r == 0)
                return;
            if (r == 3)
                break;
            var (mx, my) = Hands.Mouse();
            route.Add($"{mx - cx},{my - cy},{r}");
            n++;
            if (n >= 15)
            {
                Toast.Show("That's 15 clicks, the most a route can have.", 3000);
                break;
            }
        }
        try
        {
            foreach (var k in AuditKeys)
            {
                W("Audit", k + "X", pts[k].X);
                W("Audit", k + "Y", pts[k].Y);
            }
            W("Audit", "W", cw);
            W("Audit", "H", ch);
            Ini.Write(ITrakFile, "Audit", "Route", string.Join(";", route));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Teach.Box("Couldn't save the spots to " + ITrakFile, T, true);
            return;
        }
        Hands.Activity($"iTrak: audit spots taught (Audit window {cw}x{ch}, Requested By route {n} clicks) (new app)");
        Teach.Box($"Saved (Requested By route: {n} click{(n == 1 ? "" : "s")}).\n\nNow open an audit, pick the employee on its Audit tab and copy their number, then type ;audit. Enter fills the Detail tab; you check it and Save.\n\nKeep the Audit window the same size and in the same place it is now (the Requested By clicks are measured from it).", T);
    });
}
