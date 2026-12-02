using System.IO;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>One daily log to fill in iTrak (a code word's  >> Location | Topic | Reference, or a full-entry log).</summary>
public sealed record EntryJob(string Name, string Location, string Topic, string Reference, string Synopsis, bool End, bool FromCodeWord, bool UseOpen);

/// <summary>
/// iTrak's daily logs, the way Watchlog does them (ITrakNewLog, RunEntry,
/// EntrySaveClick): click New daily log at the taught spot, wait for the new
/// Daily Log Entry window, click each taught field and type or paste into
/// it, End Time Now for logs that end with  | end, Save only when Save
/// after fill is on. The spots are the ones you taught Watchlog
/// (%LOCALAPPDATA%\Watchlog\itrak.ini, or the team's copy for your screen
/// scaling), so nothing has to be taught again.
/// </summary>
internal static partial class ITrak
{
    private static AppData D => Hands.Data;
    private static string ITrakFile => Path.Combine(D.Paths.Data, "itrak.ini");
    private static string LastUsedFile => Path.Combine(D.Paths.Data, "last used.ini");
    private static readonly string[] EntryFields = { "Location", "Topic", "Reference", "Synopsis" };
    private static IIniStore Ini => WinIniStore.Instance;

    /// <summary>The last full-entry log, for Repeat last log.</summary>
    public static EntryJob? LastRun;

    public static IntPtr ITrakWin()
    {
        var w = Hands.Windows(D.Cfg("ITrak", "Window", "iTrak ahk_exe wfica32.exe").Trim());
        return w.Count > 0 ? w[0] : IntPtr.Zero;
    }

    public static List<IntPtr> EntryWins() => Hands.Windows(D.Cfg("ITrak", "EntryWindow", "Daily Log Entry ahk_exe wfica32.exe").Trim());

    private static string TeamFile()
    {
        var shared = D.Cfg("Templates", "Shared", "").Trim(' ', '\t', '"');
        if (shared == "")
            return "";
        var dir = Path.GetDirectoryName(shared);
        return string.IsNullOrEmpty(dir) ? "" : Path.Combine(dir, "itrak.ini");
    }

    private static string TeamSection => "Clicks-" + Hands.ScreenDpi();

    /// <summary>The New daily log click(s): X1 Y1 [X2 Y2] W H Clicks, or null when not taught.</summary>
    public static Dictionary<string, int>? LoadClicks(out string src)
    {
        src = "";
        string file = ITrakFile, sec = "Clicks";
        if (Ini.Read(file, sec, "X1") != "")
            src = "here";
        else
        {
            var tf = TeamFile();
            if (tf != "" && File.Exists(tf) && Ini.Read(tf, TeamSection, "X1") != "")
            {
                src = "team";
                file = tf;
                sec = TeamSection;
            }
        }
        if (src == "")
            return null;
        var c = new Dictionary<string, int>();
        foreach (var k in new[] { "X1", "Y1", "W", "H" })
        {
            if (!int.TryParse(Ini.Read(file, sec, k).Trim(), out var v))
                return null;
            c[k] = v;
        }
        int x2 = 0, y2 = 0;
        bool two = Ini.Read(file, sec, "Clicks").Trim() == "2"
            && int.TryParse(Ini.Read(file, sec, "X2").Trim(), out x2)
            && int.TryParse(Ini.Read(file, sec, "Y2").Trim(), out y2);
        if (two)
        {
            c["X2"] = x2;
            c["Y2"] = y2;
        }
        c["Clicks"] = two ? 2 : 1;
        return c;
    }

    /// <summary>The taught daily log field spots (LocationX ... W H, EndNow, Save), or null when not taught.</summary>
    public static Dictionary<string, int>? LoadFields()
    {
        var c = new Dictionary<string, int>();
        foreach (var k in EntryFields)
            foreach (var ax in new[] { "X", "Y" })
            {
                if (!int.TryParse(Ini.Read(ITrakFile, "Fields", k + ax).Trim(), out var v))
                    return null;
                c[k + ax] = v;
            }
        foreach (var k in new[] { "W", "H" })
        {
            if (!int.TryParse(Ini.Read(ITrakFile, "Fields", k).Trim(), out var v))
                return null;
            c[k] = v;
        }
        foreach (var pair in new[] { "EndNow", "Save" })
            if (int.TryParse(Ini.Read(ITrakFile, "Fields", pair + "X").Trim(), out var px) && int.TryParse(Ini.Read(ITrakFile, "Fields", pair + "Y").Trim(), out var py))
            {
                c[pair + "X"] = px;
                c[pair + "Y"] = py;
            }
        return c;
    }

    public static bool SaveAfterFillOn()
    {
        var v = Ini.Read(LastUsedFile, "ITrak", "SaveAfterFill").Trim();
        if (v == "")
            v = D.Cfg("ITrak", "SaveAfterFill", "no");
        return v.Trim().ToLowerInvariant() is "yes" or "on" or "1" or "true";
    }

    /// <summary>Clicks New daily log. Returns the clicks made (0 = it didn't).</summary>
    public static int NewLog(bool count = true)
    {
        var c = LoadClicks(out var src);
        if (c is null)
        {
            Toast.Box("iTrak's new daily log click hasn't been taught on this PC yet (and the team folder has none for this screen).\n\nTeach it once: tray > iTrak > Teach the click (" + Hotkeys.LabelOf("itrakteach") + ") and follow the steps.", "New iTrak daily log");
            return 0;
        }
        var win = ITrakWin();
        if (win == IntPtr.Zero)
        {
            Toast.Show("iTrak isn't open.", 2000);
            return 0;
        }
        Hands.WaitModifiers(250);
        var (ox, oy) = Hands.Mouse();
        bool wasActive = Native.GetForegroundWindow() == win;
        if (!Hands.Activate(win, 2000))
        {
            Toast.Show("Couldn't bring iTrak to the front.", 2500);
            return 0;
        }
        if (!wasActive)
            Hands.SpeedWait(300, 100);
        int pause = Hands.SpeedMs("ITrak", "Pause", 300, 80);
        int w0 = c["W"], h0 = c["H"];
        var (_, _, cw, ch) = Hands.Client(win);
        if (D.Cfg("ITrak", "RefuseIfResized", "no").Trim().ToLowerInvariant() is "yes" or "on" or "1" or "true" && (Math.Abs(cw - w0) > 2 || Math.Abs(ch - h0) > 2))
        {
            Toast.Show($"The iTrak window isn't the size it was when taught ({cw}x{ch} now, {w0}x{h0} then). Put it back, or teach again.", 4000);
            Hands.Activity($"iTrak new daily log: not clicked (window {cw}x{ch}, taught at {w0}x{h0})");
            return 0;
        }
        int n = c["Clicks"];
        for (int k = 1; k <= n; k++)
        {
            if (!Hands.Spot(win, c["X" + k], c["Y" + k], w0, h0, out var x, out var y) || !Hands.OnScreen(x, y))
            {
                Toast.Show("The iTrak window is too small for the taught spot (or off the screen). Make it bigger, or teach again.", 4000);
                Hands.Activity($"iTrak new daily log: not clicked (spot {k} outside the window)");
                Hands.MoveMouse(ox, oy);
                return 0;
            }
            if (Native.GetForegroundWindow() != win)
            {
                Toast.Show("iTrak lost the front. Nothing more was clicked.", 3000);
                Hands.Activity($"iTrak new daily log: stopped before click {k} (iTrak lost the front)");
                return 0;
            }
            if (k > 1)
                Thread.Sleep(pause);
            Hands.ClickAt(x, y);
        }
        Hands.SpeedWait(60, 20);
        Hands.MoveMouse(ox, oy);
        if (count)
            Toast.Show("New daily log", 1000);
        Hands.Activity($"iTrak: new daily log clicked ({n} click{(n == 1 ? "" : "s")}, window {cw}x{ch}){(src == "team" ? " (team setup)" : "")} (new app)");
        if (count)
            Runner.Count("", 0, "iTrak new daily log", n);
        return n;
    }

    /// <summary>Fills a daily log (RunEntry). Runs on the hands thread.</summary>
    public static void RunEntry(EntryJob e, long? startedAt)
    {
        int clicks = 0;
        long t0 = Environment.TickCount64, tWin = 0;
        var f = LoadFields();
        if (f is null)
        {
            Toast.Box("The daily log fields haven't been taught on this PC yet.\n\nOpen a new daily log in iTrak, then tray > iTrak > Teach the daily log fields (" + Hotkeys.LabelOf("entryteach") + ") and follow the steps.", "Full-entry daily log");
            return;
        }
        IntPtr win = IntPtr.Zero;
        if (e.UseOpen)
        {
            var ents = EntryWins();
            var act = Native.GetForegroundWindow();
            win = ents.Contains(act) ? act : ents.FirstOrDefault();
        }
        if (win == IntPtr.Zero)
        {
            var before = EntryWins();
            int made = NewLog(false);
            if (made == 0)
                return;
            clicks += made;
            int wait = int.TryParse(D.Cfg("ITrak", "EntryWait", "8000").Trim(), out var ew) ? ew : 8000;
            var deadline = Environment.TickCount64 + wait;
            while (win == IntPtr.Zero && Environment.TickCount64 < deadline)
            {
                win = EntryWins().FirstOrDefault(h => !before.Contains(h));
                if (win == IntPtr.Zero)
                    Thread.Sleep(30);
            }
            if (win == IntPtr.Zero)
            {
                Toast.Show("The new daily log window didn't open. Nothing was filled in.", 4000);
                Hands.Activity($"Full-entry log {e.Name}: no new Daily Log Entry window appeared within {wait} ms (new app)");
                return;
            }
            Thread.Sleep(Hands.SpeedMs("ITrak", "EntrySettle", 600, 150));
        }
        tWin = Environment.TickCount64 - t0;
        if (!Hands.Activate(win, 3000))
        {
            Toast.Show("Couldn't bring the daily log to the front. Nothing was filled in.", 4000);
            Hands.Activity($"Full-entry log {e.Name}: couldn't activate the Daily Log Entry window (new app)");
            return;
        }
        int w0 = f["W"], h0 = f["H"];
        var (ox, oy) = Hands.Mouse();
        var vals = new Dictionary<string, string> { ["Location"] = e.Location, ["Topic"] = e.Topic, ["Reference"] = e.Reference, ["Synopsis"] = e.Synopsis };
        LastRun = e;
        int pause = Hands.SpeedMs("ITrak", "Pause", 300, 80);
        long keys = 0;
        foreach (var k in EntryFields)
        {
            if (vals[k] == "")
                continue;
            if (!Hands.Spot(win, f[k + "X"], f[k + "Y"], w0, h0, out var x, out var y) || !Hands.OnScreen(x, y))
            {
                Toast.Show($"The iTrak window is too small for the {k} spot (or off the screen). Stopped.", 4000);
                Hands.Activity($"Full-entry log {e.Name}: stopped before {k} (spot outside the window) (new app)");
                return;
            }
            // ;face closes its form just before this runs, so focus can still be on the form or Edge: take it back once more
            if (Native.GetForegroundWindow() != win && !Hands.Activate(win, 1500))
            {
                Toast.Show($"iTrak lost the front. Stopped before {k}.", 3000);
                Hands.Activity($"Full-entry log {e.Name}: stopped before {k} (iTrak lost the front) (new app)");
                return;
            }
            Hands.ClickAt(x, y);
            clicks++;
            Thread.Sleep(pause);
            if (k == "Synopsis")
            {
                Hands.Paste(vals[k], true);
                keys += vals[k].Length + 1;
            }
            else if (k == "Reference")
            {
                Native.PressChord(new Hotkey(Native.MOD_CONTROL, 0x41, "Ctrl+A"));
                Thread.Sleep(60);
                Hands.TypeSlow(vals[k]);
                keys += vals[k].Length + 1;
            }
            else
            {
                Hands.TypeSlow(vals[k]);
                Hands.SpeedWait(250, 120);
                Native.PressKey(Native.VK_RETURN);
                keys += 5;
            }
            Hands.SpeedWait(120, 40);
        }
        if (e.End)
        {
            if (!f.ContainsKey("EndNowX"))
            {
                Toast.Show("End Time's Now button isn't taught yet: tray > iTrak > Teach the daily log fields teaches it.", 5000);
                Hands.Activity($"Full-entry log {e.Name}: End Time Now not clicked (not taught) (new app)");
            }
            else if (Hands.Spot(win, f["EndNowX"], f["EndNowY"], w0, h0, out var x, out var y) && Hands.OnScreen(x, y) && Native.GetForegroundWindow() == win)
            {
                Hands.SpeedWait(300, 100);
                Hands.ClickAt(x, y);
                clicks++;
                Hands.SpeedWait(120, 40);
            }
            else
                Hands.Activity($"Full-entry log {e.Name}: End Time Now not clicked (spot outside the window or window lost the front) (new app)");
        }
        bool saved = false;
        if (SaveAfterFillOn())
        {
            if (!f.ContainsKey("SaveX"))
                Toast.Show("Save after fill is on, but the Save button isn't taught: tray > iTrak > Teach the Save button.", 4000);
            else if (e.Location == "" || e.Topic == "" || e.Reference == "" || e.Synopsis == "")
                Hands.Activity($"Full-entry log {e.Name}: not saved (a box is left for you to fill in) (new app)");
            else if (SaveClick(win, f, e.Name))
            {
                clicks++;
                saved = true;
            }
        }
        Hands.MoveMouse(ox, oy);
        if (Break.IsBreakLog(e.Name))
            Break.Begin(win);
        Toast.Show(saved ? "Filled in and saved: " + e.Name : "Filled in: " + e.Name, 1500);
        Hands.Activity($"Full-entry log {e.Name}: filled in ({keys} keystrokes and {clicks} clicks counted as saved; "
            + $"{(Environment.TickCount64 - t0) / 1000.0:0.0} s, of which {tWin / 1000.0:0.0} s for the new log window; speed {Hands.SpeedLevel()}) (new app)");
        Runner.Count("log", keys, "Full log: " + e.Name, clicks, startedAt);
        Runner.WriteJournal("Full log: " + e.Name, "Location: " + e.Location + "\nTopic: " + e.Topic + "\nReference: " + e.Reference + "\nSynopsis: " + e.Synopsis, keys);
    }

    private static bool SaveClick(IntPtr win, Dictionary<string, int> f, string name)
    {
        int warn = Hands.SpeedMs("ITrak", "SaveWarn", 2000, 800);
        Toast.Show($"Saving the log in {warn / 1000.0:0.0} s...  Esc stops it", warn);
        var deadline = Environment.TickCount64 + warn;
        while (Environment.TickCount64 < deadline)
        {
            if (Hands.KeyDown(0x1B))
            {
                Toast.Show("Not saved (Esc)", 1500);
                Hands.Activity($"Full-entry log {name}: Save stopped with Esc (new app)");
                return false;
            }
            Thread.Sleep(50);
        }
        if (Native.GetForegroundWindow() != win)
        {
            Hands.Activity($"Full-entry log {name}: not saved (iTrak lost the front) (new app)");
            return false;
        }
        if (!Hands.Spot(win, f["SaveX"], f["SaveY"], f["W"], f["H"], out var x, out var y) || !Hands.OnScreen(x, y))
        {
            Hands.Activity($"Full-entry log {name}: not saved (Save spot outside the window) (new app)");
            return false;
        }
        Hands.ClickAt(x, y);
        Hands.SpeedWait(120, 40);
        Hands.Activity($"Full-entry log {name}: Save clicked (new app)");
        return true;
    }
}
