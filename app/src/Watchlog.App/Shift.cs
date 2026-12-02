using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// Start of shift (Ctrl+Alt+L), end of shift (Ctrl+Alt+Shift+L), window layout,
/// SDS (log out, sign back in, kept out of the Alert Grid's spot), the app
/// switching keys and window info: Watchlog v3.40.4's, in the same files.
/// </summary>
internal static class Shift
{
    private static AppData D => Hands.Data;
    private static WinIniStore Ini => WinIniStore.Instance;
    private static string LayoutFile => Path.Combine(D.Paths.Data, "layout.ini");
    private static string LastUsed => Path.Combine(D.Paths.Data, "last used.ini");

    private static bool Yes(string key, string section, string def) =>
        !Regex.IsMatch(D.Cfg(section, key, def).Trim().ToLowerInvariant(), "^(no|off|0|false)$");

    internal static string BrowserExe() => Regex.IsMatch(D.Cfg("Paths", "Browser", "edge").Trim().ToLowerInvariant(), "^(chrome|google chrome)$") ? "chrome.exe" : "msedge.exe";
    internal static string BrowserName() => BrowserExe() == "chrome.exe" ? "Chrome" : "Edge";

    internal static bool Ask(string text, string title, bool defaultNo = false)
    {
        bool r = false;
        Application.Current.Dispatcher.Invoke(() =>
            r = MessageBox.Show(text, title, MessageBoxButton.YesNo, MessageBoxImage.Question, defaultNo ? MessageBoxResult.No : MessageBoxResult.Yes) == MessageBoxResult.Yes);
        return r;
    }

    private static void Say(string text, string title, bool warn = false) =>
        Application.Current.Dispatcher.Invoke(() => MessageBox.Show(text, title, MessageBoxButton.OK, warn ? MessageBoxImage.Warning : MessageBoxImage.Information));

    // ---------- paths ----------
    internal static string Resolve(string path)
    {
        if (!path.Contains('*') && !path.Contains('?'))
            return path;
        var parts = path.Split('\\');
        return ResolveParts(parts[0], parts, 1);
    }

    private static string ResolveParts(string baseDir, string[] parts, int i)
    {
        if (i >= parts.Length)
            return File.Exists(baseDir) || Directory.Exists(baseDir) ? baseDir : "";
        var part = parts[i];
        if (!part.Contains('*') && !part.Contains('?'))
            return ResolveParts(baseDir + "\\" + part, parts, i + 1);
        if (!Directory.Exists(baseDir + "\\"))
            return "";
        IEnumerable<string> found;
        try
        {
            found = i == parts.Length - 1
                ? Directory.EnumerateFileSystemEntries(baseDir + "\\", part).Select(Path.GetFileName).OfType<string>()
                : Directory.EnumerateDirectories(baseDir + "\\", part).Select(Path.GetFileName).OfType<string>();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return ""; }
        foreach (var name in found.OrderByDescending(VersionOf, Comparer<Version>.Create((a, b) => a.CompareTo(b))))
        {
            var r = ResolveParts(baseDir + "\\" + name, parts, i + 1);
            if (r != "")
                return r;
        }
        return "";
    }

    private static Version VersionOf(string name)
    {
        var nums = Regex.Matches(name, @"\d+").Select(m => int.TryParse(m.Value, out var n) ? n : 0).ToList();
        while (nums.Count < 2) nums.Add(0);
        return new Version(nums[0], nums[1], nums.Count > 2 ? nums[2] : 0, nums.Count > 3 ? nums[3] : 0);
    }

    internal static bool IsBally(string path) => path.Contains("SDSUI") || path.Contains("CMPDesktop") || path.Contains("AlertGridUI");

    internal static string DefaultStartWindow(string path) =>
        path.Contains("AlertGridUI") ? "Alert Grid ahk_exe javaw.exe" : path.Contains("SDSUI") ? "SDS ahk_exe javaw.exe" : path.Contains("CMPDesktop") ? "ahk_exe CMPDesktop.exe" : "";

    private sealed record StartApp(string Path, string Win);

    private static List<StartApp> StartApps()
    {
        var list = new List<StartApp>();
        var own = D.Paths.Settings;
        var team = D.Paths.TeamSettings(D.Settings);
        string file = "";
        foreach (var f in new[] { own, team })
        {
            if (f == "" || !File.Exists(f))
                continue;
            for (int i = 1; i <= 9; i++)
                if (Ini.Read(f, "StartOfShift", "Run" + i, "").Trim() != "")
                {
                    file = f;
                    break;
                }
            if (file != "")
                break;
        }
        if (file != "")
        {
            for (int i = 1; i <= 9; i++)
            {
                var p = Ini.Read(file, "StartOfShift", "Run" + i, "").Trim();
                var w = Ini.Read(file, "StartOfShift", "Window" + i, "").Trim();
                if (p != "")
                    list.Add(new StartApp(p, w != "" ? w : DefaultStartWindow(p)));
            }
        }
        else
            foreach (var p in new[] { @"C:\BallyTechnologies\AlertGridUI*\AlertGridUI\AlertGridUI.bat", @"C:\BallyTechnologies\SDSUI*\SDSUI\SDSUI.bat", @"C:\BallyTechnologies\CMPDesktop*\CMPDesktop\CMPDesktop.exe" })
                list.Add(new StartApp(p, DefaultStartWindow(p)));
        return list;
    }

    // ---------- Edge ----------
    private static List<IntPtr> BrowserWindows() =>
        Win.All(h => Win.Class(h) == "Chrome_WidgetWin_1" && Hands.ExeOf(h).Equals(BrowserExe(), StringComparison.OrdinalIgnoreCase) && Win.Title(h) != "");

    private static bool TabHas(string title, string words) =>
        words.Split('|').Select(w => w.Trim()).Any(w => w != "" && title.Contains(w, StringComparison.OrdinalIgnoreCase));

    private static void EdgeToFront(bool wait)
    {
        var want = D.Cfg("Paths", "CitrixTab", "Citrix|apps.gcgaming.com").Trim() + "|apps.gcgaming.com";
        var stop = Environment.TickCount64 + (wait ? 15000 : 0);
        while (true)
        {
            foreach (var h in BrowserWindows())
                if (TabHas(Win.Title(h), want))
                {
                    Hands.Activate(h, 1500);
                    Hands.Activity("Citrix page: Edge window brought to the front (" + Win.Title(h) + ")");
                    return;
                }
            if (Environment.TickCount64 >= stop)
            {
                if (wait)
                    Hands.Activity("Citrix page: no Edge window with the page appeared");
                if (wait && BrowserWindows().FirstOrDefault() is { } first && first != IntPtr.Zero)
                    Hands.Activate(first, 1500);
                return;
            }
            Thread.Sleep(500);
        }
    }

    // ---------- start of shift ----------
    public static void Start()
    {
        Break.Reset();
        CountSheetWindow.ShiftReset();
        var since = Forms.FromStamp(Ini.Read(LastUsed, "Tables", "Since", "").Trim());
        if (since is { } s && Forms.HoursBetween(s, DateTime.Now) >= 8)
            Ini.DeleteSection(LastUsed, "Tables");
        bool sites = true;
        if (BrowserWindows().Count > 0)
            sites = Ask("Edge is already open, so the Citrix page is probably open too.\n\nOpen it again?", "Start of shift", defaultNo: true);
        var began = Environment.TickCount64;
        int secs = int.TryParse(D.Cfg("Paths", "LaunchWait", "20").Trim(), out var lw) ? Math.Max(lw, 20) : 20;
        Toast.Show("Opening work apps...", 60000);
        var missing = "";
        var started = new List<string>();
        var startedApps = new List<StartApp>();
        foreach (var app in StartApps())
        {
            if (app.Win != "" && Hands.Windows(app.Win).Count > 0)
                continue;
            var p = Resolve(app.Path);
            if (app.Path.Contains('\\') && (p == "" || !File.Exists(p)))
            {
                missing += "   " + app.Path + "\n";
                continue;
            }
            if (started.Count > 0)
                Thread.Sleep(500);
            try
            {
                Process.Start(new ProcessStartInfo(p) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(p) ?? "" });
            }
            catch (Exception)
            {
                missing += "   " + app.Path + "\n";
                continue;
            }
            started.Add(app.Win);
            startedApps.Add(app);
        }
        var deadline = began + secs * 1000L;
        foreach (var w in started)
            while (w != "" && Hands.Windows(w).Count == 0 && Environment.TickCount64 < deadline)
                Thread.Sleep(200);
        Thread.Sleep(800);
        if (Yes("SignIn", "StartOfShift", "yes"))
            SignInStarted(startedApps);
        Toast.Show("Opening Citrix page...", 60000);
        if (sites)
        {
            var citrix = D.Cfg("Paths", "CitrixUrl", "https://apps.gcgaming.com/Citrix/GCGCWeb/").Trim();
            var face = D.Cfg("Paths", "FaceUrl", "https://itrakappprod.olgnetwork.ca/iTrak/login.aspx").Trim();
            if (citrix == "")
                missing += "   CitrixUrl in settings.ini is empty\n";
            else
            {
                try
                {
                    Process.Start(new ProcessStartInfo(BrowserExe(), (face != "" ? "\"" + face + "\" " : "") + "\"" + citrix + "\"") { UseShellExecute = true });
                }
                catch (Exception)
                {
                    missing += "   " + BrowserName() + " (" + BrowserExe() + ")\n";
                }
            }
        }
        Toast.Hide();
        if (sites)
            EdgeToFront(true);
        if (Yes("AfterStart", "Layout", Runner.ModuleDefault("LayoutAfterStart") ? "yes" : "no"))
        {
            RestoreLayout(true);
            Sds.KeepInSpot(Math.Min(SdsWatchSecs(), 900), "start of shift");
        }
        if (sites)
            EdgeToFront(false);
        if (missing != "")
            Say("These weren't found, so they didn't open:\n\n" + missing + "\nCheck [StartOfShift] in settings.ini", "Watchlog", true);
    }

    public static int SdsWatchSecs() => int.TryParse(D.Cfg("Layout", "SdsWatchSeconds", "120").Trim(), out var n) && n >= 0 ? Math.Min(n, 900) : 120;

    private static void SignInStarted(List<StartApp> apps)
    {
        var list = new List<(string Win, string Name)>();
        foreach (var app in apps)
        {
            var w = app.Win != "" ? app.Win : DefaultStartWindow(app.Path);
            if (w == "" || !IsBally(app.Path))
                continue;
            list.Add((w, app.Path.Contains("SDSUI") ? "SDS" : app.Path.Contains("CMPDesktop") ? "CMP" : "Alert Grid"));
        }
        if (list.Count == 0)
            return;
        Toast.Hide();
        if (!Ask("Sign in to " + string.Join(", ", list.Select(l => l.Name)) + " now with your saved logins?\n\nEach program comes to the front and its login is typed.", "Start of shift"))
        {
            Hands.Activity("Start of shift: sign-in skipped");
            return;
        }
        foreach (var (win, name) in list)
        {
            var h = Win.Wait(() => Hands.Windows(win).FirstOrDefault(), 10000, 200);
            if (h == IntPtr.Zero)
            {
                Hands.Activity("Start of shift sign-in: " + name + " window not found");
                continue;
            }
            if (!Hands.Activate(h, 3000))
            {
                Hands.Activity("Start of shift sign-in: couldn't bring " + name + " to the front");
                continue;
            }
            Thread.Sleep(1500);
            if (Logins.ForFront() is not { } rec)
            {
                Hands.Activity("Start of shift sign-in: no saved login is locked to " + name);
                continue;
            }
            Logins.Type(Picker.Typed(rec.Trig, KeyHook.Prefix()), rec.User, rec.Win, rec.Pw, rec.Remind);
            Thread.Sleep(3000);
        }
    }

    // ---------- end of shift ----------
    private static string CloseApps() => D.Cfg("EndOfShift", "Close", Runner.NewOperator()
        ? "outlook.exe, olk.exe, ms-teams.exe, Teams.exe, javaw.exe, CMPDesktop.exe, wfica32.exe, " + BrowserExe() + ", explorer.exe"
        : "outlook.exe, olk.exe, ms-teams.exe, Teams.exe, javaw.exe, CMPDesktop.exe, wfica32.exe, Spotify.exe, msedge.exe, explorer.exe").Trim();

    private static List<IntPtr> CloseTarget(string exe) =>
        exe.Equals("explorer.exe", StringComparison.OrdinalIgnoreCase)
            ? Win.All(h => Win.Class(h) == "CabinetWClass" && Hands.ExeOf(h).Equals("explorer.exe", StringComparison.OrdinalIgnoreCase))
            : Win.All(h => Hands.ExeOf(h).Equals(exe, StringComparison.OrdinalIgnoreCase));

    public static void End()
    {
        var apps = CloseApps();
        if (!Ask("Log out of SDS and close all work apps?\n\nThis closes: " + apps + "\n\nDid you enter your End of Shift log first? (Ctrl+Alt+J has your shift summary.)", "End of Shift", defaultNo: true))
            return;
        if (!Sds.LogOut())
        {
            bool ok = false;
            Application.Current.Dispatcher.Invoke(() =>
                ok = MessageBox.Show("Watchlog couldn't log you out of SDS by itself.\n\nLog out of SDS now (the lock button next to the red X, then Yes), then press OK to close everything.\n\nCancel stops here and closes nothing.",
                    "End of Shift", MessageBoxButton.OKCancel, MessageBoxImage.Warning) == MessageBoxResult.OK);
            if (!ok)
                return;
        }
        JournalEnd();
        var list = apps.Split(',').Select(a => a.Trim()).Where(a => a != "").ToList();
        foreach (var exe in list)
            foreach (var h in CloseTarget(exe))
                Win.Close(h);
        Toast.Show("Closing work apps...", 5000);
        Thread.Sleep(5000);
        var left = list.Where(e => CloseTarget(e).Count > 0).ToList();
        if (left.Count > 0)
        {
            var names = string.Join("", left.Select(e => "   " + Win.Title(CloseTarget(e)[0])[..Math.Min(50, Win.Title(CloseTarget(e)[0]).Length)] + "  (" + e + ")\n"));
            if (Ask("These didn't close (check for an \"Are you sure?\" popup):\n\n" + names + "\nForce them closed? Anything unsaved in them will be lost.", "End of Shift", defaultNo: true))
            {
                foreach (var exe in left)
                {
                    if (exe.Equals("explorer.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (var h in CloseTarget(exe))
                            Win.Close(h);
                        continue;
                    }
                    for (int i = 0; i < 10; i++)
                    {
                        var procs = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe));
                        if (procs.Length == 0)
                            break;
                        foreach (var p in procs)
                        {
                            try { p.Kill(); } catch (Exception) { }
                        }
                        Thread.Sleep(100);
                    }
                }
            }
        }
        Toast.Show("Done. Have a good one!", 2500);
    }

    /// <summary>The shift ends: the call pad is emptied and the journal says so.</summary>
    private static void JournalEnd()
    {
        Ini.Write(D.Paths.TimeSaved, "Shift", "Ended", "1");
        Application.Current.Dispatcher.Invoke(() =>
        {
            PadState.Current = new PadCall();
            PadState.History = new List<PadCall>();
            try
            {
                File.Delete(Path.Combine(D.Paths.Data, "call pad.txt"));
                File.Delete(Path.Combine(D.Paths.Data, "call pad history.txt"));
            }
            catch (IOException) { }
            CallPadWindow.Instance?.Cleared();
        });
        foreach (var dir in D.Paths.JournalFolders)
        {
            var (file, open) = JournalWriter.Latest(dir, DateTime.Now);
            if (open)
            {
                try { JournalWriter.Append(file, "=== Shift ended " + DateTime.Now.ToString("HH:mm") + " ===\n\n"); } catch (IOException) { }
                return;
            }
        }
    }

    // ---------- window layout ----------
    private static bool LayoutSkip(IntPtr h)
    {
        if (!Win.Exists(h) || Win.Title(h) == "")
            return true;
        var cls = Win.Class(h);
        if (cls is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")
            return true;
        return Win.IsTool(h) || Win.Pid(h) == Environment.ProcessId;
    }

    public static string LayoutKind(IntPtr h, string exe)
    {
        if (!exe.Equals("javaw.exe", StringComparison.OrdinalIgnoreCase))
            return "";
        var t = Win.Title(h);
        return Regex.IsMatch(t, @"^Alert Grid\b", RegexOptions.IgnoreCase) ? "AlertGrid" : Regex.IsMatch(t, @"^SDS\b", RegexOptions.IgnoreCase) ? "SDS" : "Java";
    }

    public static bool SkipForLayout(IntPtr h) => LayoutSkip(h);

    public static void SaveLayout()
    {
        try { File.Delete(LayoutFile); } catch (IOException) { }
        var seen = new Dictionary<string, int>();
        int n = 0;
        foreach (var h in Win.All())
        {
            if (LayoutSkip(h))
                continue;
            var exe = Hands.ExeOf(h);
            if (Regex.IsMatch(exe, "^AutoHotkey", RegexOptions.IgnoreCase) || Win.Minimized(h))
                continue;
            var (x, y, w, hh) = Win.Rect(h);
            var kind = LayoutKind(h, exe);
            var key = exe + "|" + kind;
            seen[key] = seen.TryGetValue(key, out var c) ? c + 1 : 1;
            n++;
            var sec = "W" + n;
            Ini.Write(LayoutFile, sec, "exe", exe);
            Ini.Write(LayoutFile, sec, "kind", kind);
            Ini.Write(LayoutFile, sec, "nth", seen[key].ToString());
            Ini.Write(LayoutFile, sec, "x", x.ToString());
            Ini.Write(LayoutFile, sec, "y", y.ToString());
            Ini.Write(LayoutFile, sec, "w", w.ToString());
            Ini.Write(LayoutFile, sec, "h", hh.ToString());
            Ini.Write(LayoutFile, sec, "max", Win.Maximized(h) ? "1" : "0");
        }
        Ini.Write(LayoutFile, "Layout", "count", n.ToString());
        Ini.Write(LayoutFile, "Layout", "format", "2");
        Hands.Activity("Window layout saved: " + n + " windows");
        Toast.Show("Saved where " + n + " windows are.", 2500);
    }

    public static void RestoreLayout(bool auto = false)
    {
        if (!File.Exists(LayoutFile))
        {
            if (!auto)
                Say("No layout saved yet.\n\nArrange your windows, then press Ctrl+Alt+Shift+S.", "Watchlog");
            return;
        }
        var prev = Native.GetForegroundWindow();
        int count = int.TryParse(Ini.Read(LayoutFile, "Layout", "count", "0"), out var cn) ? cn : 0;
        bool old = Ini.Read(LayoutFile, "Layout", "format", "1") != "2";
        var byKey = new Dictionary<string, List<IntPtr>>();
        bool oldJava = false;
        foreach (var h in Win.All())
        {
            if (LayoutSkip(h))
                continue;
            var exe = Hands.ExeOf(h);
            var key = exe + "|" + (old ? "" : LayoutKind(h, exe));
            if (old && exe.Equals("javaw.exe", StringComparison.OrdinalIgnoreCase))
                oldJava = true;
            if (!byKey.TryGetValue(key, out var l))
                byKey[key] = l = new List<IntPtr>();
            l.Add(h);
        }
        int moved = 0;
        for (int i = 1; i <= count; i++)
        {
            var sec = "W" + i;
            var exe = Ini.Read(LayoutFile, sec, "exe", "");
            var key = exe + "|" + (old ? "" : Ini.Read(LayoutFile, sec, "kind", ""));
            int nth = int.TryParse(Ini.Read(LayoutFile, sec, "nth", "1"), out var nn) ? nn : 1;
            if (exe == "" || !byKey.TryGetValue(key, out var l2) || l2.Count < nth)
                continue;
            var h = l2[nth - 1];
            int N(string k, int d) => int.TryParse(Ini.Read(LayoutFile, sec, k, d.ToString()), out var v) ? v : d;
            bool min = Win.Minimized(h), max = Win.Maximized(h);
            if (auto && min)
                continue;
            if (min || max)
                Win.Restore(h);
            Win.Move(h, N("x", 0), N("y", 0), N("w", 800), N("h", 600));
            if (N("max", 0) == 1)
                Win.Maximize(h);
            moved++;
        }
        if (auto && prev != IntPtr.Zero && Win.Exists(prev))
            Hands.Activate(prev, 1000);
        Hands.Activity("Window layout put back: " + moved + " of " + count + " windows" + (auto ? " (after start of shift)" : "") + (old ? " (layout saved before v3.19.3)" : ""));
        if (oldJava && Ini.Read(LayoutFile, "Layout", "asked", "0") != "1")
        {
            Ini.Write(LayoutFile, "Layout", "asked", "1");
            Say("Watchlog now tells SDS and Alert Grid apart when it puts your windows back, but your layout was saved before that.\n\nPut SDS and Alert Grid where they belong, then press Ctrl+Alt+Shift+S to save your layout again. You only need to do this once.", "Watchlog");
        }
        else if (!auto)
            Toast.Show("Put " + moved + " windows back.", 2500);
    }

    // ---------- window info ----------
    public static void WindowInfo()
    {
        var f = Native.GetForegroundWindow();
        var text = "Title: " + Win.Title(f) + "  |  Program: " + Hands.ExeOf(f) + "  |  Class: " + Win.Class(f);
        var (mx, my) = Hands.Mouse();
        var under = Win.All(h => { var r = Win.Rect(h); return mx >= r.X && mx < r.X + r.W && my >= r.Y && my < r.Y + r.H; }).FirstOrDefault();
        if (under != IntPtr.Zero)
            text += "\nUnder the mouse: " + Win.Title(under) + "  |  Program: " + Hands.ExeOf(under) + "  |  Class: " + Win.Class(under);
        Application.Current.Dispatcher.Invoke(() =>
        {
            try { Clipboard.SetText(text); } catch (System.Runtime.InteropServices.COMException) { }
        });
        Toast.Show(text.Replace("  |  ", "\n") + "\n(Copied to clipboard)", 6000);
    }
}

/// <summary>SDS: log out, sign back in by itself, and kept out of the Alert Grid's spot.</summary>
internal static class Sds
{
    private static AppData D => Hands.Data;
    private static WinIniStore Ini => WinIniStore.Instance;
    private static string LayoutFile => Path.Combine(D.Paths.Data, "layout.ini");
    private static readonly Regex Welcome = new(@"^SDS\b.*Welcome", RegexOptions.IgnoreCase);

    /// <summary>The logged-in SDS window ("SDS | Welcome, ..."), or 0.</summary>
    public static IntPtr Window() => Win.Of("javaw.exe", Welcome).FirstOrDefault();

    /// <summary>The SDS window on its login screen, or 0.</summary>
    public static IntPtr LoginScreen() =>
        Win.Of("javaw.exe").FirstOrDefault(h => Regex.IsMatch(Win.Title(h), @"^SDS\b", RegexOptions.IgnoreCase) && !Win.Title(h).Contains("Welcome"));

    private static (IntPtr Ctrl, int X, int Y)? LockButton(IntPtr sds)
    {
        var found = "";
        foreach (var c in Win.Children(sds))
        {
            if (Win.Class(c) != "ToolbarWindow32")
                continue;
            int n = Win.Msg(c, 0x418);
            found += n + " ";
            if (n != 5)
                continue;
            int size = Win.Msg(c, 0x43A);
            int w = size & 0xFFFF, h = (size >> 16) & 0xFFFF;
            return (c, w * 3 + w / 2, h / 2);
        }
        Hands.Activity("End of shift: SDS lock button not found (toolbar buttons: " + (found == "" ? "no toolbar" : found.Trim()) + ")");
        return null;
    }

    private static IntPtr LogoutQuestion(int ms)
    {
        var stop = Environment.TickCount64 + ms;
        while (true)
        {
            foreach (var h in Win.Of("javaw.exe", null, "#32770"))
                if (Win.DialogText(h).Contains("logged out"))
                    return h;
            if (Environment.TickCount64 >= stop)
                return IntPtr.Zero;
            Thread.Sleep(100);
        }
    }

    /// <summary>Logs out of SDS the way you would by hand. True when logged out or wasn't logged in.</summary>
    public static bool LogOut()
    {
        var sds = Window();
        if (sds == IntPtr.Zero)
            return true;
        if (LockButton(sds) is not { } lk)
            return false;
        if (Win.Minimized(sds))
            Win.Restore(sds);
        Hands.Activate(sds, 2000);
        Win.ClickControl(lk.Ctrl, lk.X, lk.Y);
        var dlg = LogoutQuestion(2000);
        if (dlg == IntPtr.Zero)
        {
            var r = Win.Rect(lk.Ctrl);
            Hands.Activate(sds, 1000);
            Hands.ClickAt(r.X + lk.X, r.Y + lk.Y);
            dlg = LogoutQuestion(3000);
        }
        if (dlg == IntPtr.Zero)
        {
            Hands.Activity("End of shift: SDS logout question didn't appear");
            return false;
        }
        var yes = Win.Children(dlg).FirstOrDefault(c => Win.Class(c) == "Button");
        if (yes == IntPtr.Zero || !Win.Text(yes).Contains("Yes"))
            return false;
        Win.Press(yes);
        for (int i = 0; i < 100; i++)
        {
            Thread.Sleep(100);
            if (!Win.Exists(dlg) && Window() == IntPtr.Zero)
            {
                Hands.Activity("End of shift: logged out of SDS");
                return true;
            }
        }
        Hands.Activity("End of shift: SDS still looked logged in after Yes");
        return false;
    }

    /// <summary>Ctrl+Alt+K.</summary>
    public static void Logout()
    {
        if (Window() == IntPtr.Zero)
        {
            Toast.Show("SDS isn't logged in on this PC.");
            return;
        }
        if (LogOut())
            Toast.Show("Logged out of SDS.", 2500);
        else
            Toast.Box("Watchlog couldn't log you out of SDS by itself.\n\nLog out by hand: the lock button next to the red X, then Yes.", "Log out of SDS");
    }

    // ---------- sign back in ----------
    private static System.Threading.Timer? _resign;
    private static int _tries;
    private static int ResignMinutes() => int.TryParse(D.Cfg("SDS", "ResignMinutes", "62").Trim(), out var n) && n >= 0 && n <= 600 ? n : 62;

    /// <summary>Typing the SDS login starts the countdown (the login code calls this).</summary>
    public static void StartResign()
    {
        _tries = 0;
        int m = ResignMinutes();
        if (m == 0)
            return;
        try { Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Watchlog").SetValue("LastSDSLogin", Forms.Stamp(DateTime.Now)); } catch (Exception) { }
        Arm(m * 60);
    }

    /// <summary>After the app starts again: picks the countdown back up.</summary>
    public static void ResumeResign()
    {
        _tries = 0;
        int m = ResignMinutes();
        if (m == 0)
            return;
        var s = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Watchlog")?.GetValue("LastSDSLogin") as string;
        if (Forms.FromStamp(s ?? "") is not { } last)
            return;
        int left = m * 60 - (int)(DateTime.Now - last).TotalSeconds;
        if (left > 0)
            Arm(left);
        else if (left > -600)
            Arm(1);
    }

    private static void Arm(int secs)
    {
        _resign?.Dispose();
        _resign = new System.Threading.Timer(_ => Runner.OnHands(ResignDue), null, Math.Max(secs, 1) * 1000L, Timeout.Infinite);
    }

    private static void ResignDue()
    {
        if (ResignMinutes() == 0)
            return;
        bool busy = false;
        Application.Current.Dispatcher.Invoke(() => busy = Application.Current.Windows.OfType<Window>().Any(w => w.IsActive));
        if (busy)
        {
            Arm(30);
            return;
        }
        var sds = LoginScreen();
        if (sds == IntPtr.Zero)
        {
            if (Window() != IntPtr.Zero && ++_tries <= 6)
            {
                Arm(60);
                return;
            }
            Hands.Activity("SDS sign-in: " + (Window() != IntPtr.Zero ? "SDS still said Welcome after 6 looks" : "no SDS login screen found") + ", nothing typed");
            return;
        }
        var waited = 0;
        while (Hands.IdleMs() < 1500 && waited < 15000)
        {
            Thread.Sleep(300);
            waited += 300;
        }
        var prev = Native.GetForegroundWindow();
        Toast.Show("Signing back into SDS...", 4000);
        if (!Hands.Activate(sds, 3000))
        {
            Hands.Activity("SDS sign-in: couldn't bring SDS to the front");
            return;
        }
        Thread.Sleep(1000);
        var rec = Rec(sds);
        if (rec is null)
        {
            Hands.Activity("SDS sign-in: no saved login is locked to SDS");
            return;
        }
        Hands.Activate(sds, 2000);
        Hands.Activity("SDS sign-in: signing back in by itself");
        Logins.Type(Picker.Typed(rec.Trig, KeyHook.Prefix()), rec.User, rec.Win, rec.Pw, rec.Remind);
        Thread.Sleep(3000);
        if (prev != IntPtr.Zero && prev != sds && Win.Exists(prev))
            Hands.Activate(prev, 1000);
        KeepInSpot(Math.Min(Shift.SdsWatchSecs(), 60), "hourly sign-in");
    }

    private static Logins.Login? Rec(IntPtr sds)
    {
        for (int i = 0; i < 2; i++)
        {
            if (Logins.ForFront() is { } r)
                return r;
            Hands.Activate(sds, 2000);
            Thread.Sleep(300);
        }
        var all = Logins.All();
        return all.FirstOrDefault(l => l.Win.Contains("SDS")) ?? all.FirstOrDefault(l => Logins.IsSdsLogin(l.User));
    }

    // ---------- keep SDS out of the Alert Grid's spot ----------
    private sealed record Spot(int X, int Y, int W, int H, int Max, string From);

    private static Spot? LayoutSpot(string kind)
    {
        if (!File.Exists(LayoutFile) || Ini.Read(LayoutFile, "Layout", "format", "1") != "2")
            return null;
        int.TryParse(Ini.Read(LayoutFile, "Layout", "count", "0"), out var n);
        for (int i = 1; i <= n; i++)
        {
            var sec = "W" + i;
            if (Ini.Read(LayoutFile, sec, "exe", "") != "javaw.exe" || Ini.Read(LayoutFile, sec, "kind", "") != kind || Ini.Read(LayoutFile, sec, "nth", "1") != "1")
                continue;
            int N(string k, int d) => int.TryParse(Ini.Read(LayoutFile, sec, k, d.ToString()), out var v) ? v : d;
            return new Spot(N("x", 0), N("y", 0), N("w", 800), N("h", 600), N("max", 0), "saved layout");
        }
        return null;
    }

    private static Spot? SdsSpot()
    {
        var m = Regex.Match(D.Cfg("Layout", "SdsSpot", "").Trim(), @"^\s*(-?\d+)\s*,\s*(-?\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*$");
        if (m.Success)
            return new Spot(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value), 0, "settings.ini SdsSpot");
        return LayoutSpot("SDS");
    }

    private static Spot? AlertSpot()
    {
        if (LayoutSpot("AlertGrid") is { } a)
            return a;
        var h = AlertGrid.Window();
        if (h == IntPtr.Zero)
            return null;
        var r = Win.Rect(h);
        return new Spot(r.X, r.Y, r.W, r.H, 0, "Alert Grid window");
    }

    private static double Overlap(Spot a, Spot b)
    {
        int w = Math.Min(a.X + a.W, b.X + b.W) - Math.Max(a.X, b.X);
        int h = Math.Min(a.Y + a.H, b.Y + b.H) - Math.Max(a.Y, b.Y);
        if (w <= 0 || h <= 0)
            return 0;
        double small = Math.Min((double)a.W * a.H, (double)b.W * b.H);
        return small > 0 ? w * h / small : 0;
    }

    private static List<IntPtr> SdsWindows() =>
        Win.Of("javaw.exe").Where(h => !Shift.SkipForLayout(h) && Shift.LayoutKind(h, "javaw.exe") == "SDS" && !Win.Minimized(h)).ToList();

    private static System.Threading.Timer? _watch;
    private static long _until;
    private static Spot? _spot;
    private static string _why = "";
    private static readonly Dictionary<IntPtr, string> Placed = new();

    public static void KeepInSpot(int secs, string why)
    {
        if (secs <= 0)
            return;
        var spot = SdsSpot();
        if (spot is null)
        {
            Hands.Activity("SDS spot: no SDS in the saved layout, so SDS isn't kept out of the Alert Grid's spot (open SDS and the Alert Grid where you want them, then Ctrl+Alt+Shift+S)");
            return;
        }
        var ag = AlertSpot();
        if (ag is not null && Overlap(spot, ag) > 0.25)
        {
            Hands.Activity("SDS spot: the " + spot.From + " has SDS over the Alert Grid's spot, nothing moved");
            if (Ini.Read(LayoutFile, "Layout", "sdsWarned", "0") != "1")
            {
                Ini.Write(LayoutFile, "Layout", "sdsWarned", "1");
                Application.Current.Dispatcher.Invoke(() => MessageBox.Show("Your saved window layout has SDS in the same spot as the Alert Grid, so Watchlog can't keep them apart.\n\nPut SDS and the Alert Grid where you want them, then press Ctrl+Alt+Shift+S to save your layout again.", "Watchlog"));
            }
            return;
        }
        _until = Environment.TickCount64 + secs * 1000L;
        _spot = spot;
        _why = why;
        lock (Placed)
        {
            Placed.Clear();
            foreach (var h in SdsWindows())
                Placed[h] = Win.Title(h);
        }
        Hands.Activity("SDS spot: keeping SDS at " + spot.X + "," + spot.Y + " (" + spot.W + "x" + spot.H + ", from the " + spot.From + ") for " + secs + " s after " + why);
        _watch?.Dispose();
        _watch = new System.Threading.Timer(_ => Tick(), null, 1000, 1000);
    }

    private static void Tick()
    {
        if (Environment.TickCount64 > _until || _spot is not { } spot)
        {
            _watch?.Dispose();
            _watch = null;
            return;
        }
        var ag = AlertSpot();
        foreach (var h in SdsWindows())
        {
            var t = Win.Title(h);
            bool max = Win.Maximized(h);
            var (x, y, w, hh) = Win.Rect(h);
            string last;
            lock (Placed)
            {
                last = Placed.TryGetValue(h, out var l) ? l : "";
                Placed[h] = t;
            }
            var reason = last == "" ? "new SDS window" : last != t ? "SDS changed screens" : "";
            if (reason == "" && ag is not null && !max && Overlap(new Spot(x, y, w, hh, 0, ""), ag) > 0.25)
                reason = "SDS was over the Alert Grid's spot";
            if (reason == "")
                continue;
            bool small = w < spot.W / 2.0 || hh < spot.H / 2.0;
            if (small)
            {
                if (Math.Abs(x - spot.X) <= 8 && Math.Abs(y - spot.Y) <= 8)
                    continue;
                Win.Move(h, spot.X, spot.Y);
            }
            else
            {
                if (!max && spot.Max == 0 && Math.Abs(x - spot.X) <= 8 && Math.Abs(y - spot.Y) <= 8 && Math.Abs(w - spot.W) <= 8 && Math.Abs(hh - spot.H) <= 8)
                    continue;
                if (max)
                    Win.Restore(h);
                Win.Move(h, spot.X, spot.Y, spot.W, spot.H);
                if (spot.Max == 1)
                    Win.Maximize(h);
            }
            Hands.Activity("SDS spot: moved SDS back to its spot (" + reason + ", " + _why + ")");
        }
    }
}
