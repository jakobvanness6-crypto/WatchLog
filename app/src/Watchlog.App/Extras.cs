using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>Batch 1 of the move: quick notes, cheat sheet, count sheet, break time, iTrak keys, repeat last log.</summary>
internal static class Extras
{
    public static void Setup(MainWindow main)
    {
        void On(string id, Action a) => Hotkeys.Get(id)!.Run = a;
        On("count", CountSheetWindow.Key);
        On("countsheet", CountSheetWindow.ShowSheet);
        On("quicknote", Notes.Add);
        On("notes", Notes.Show);
        On("cheat", CheatSheet.Show);
        On("entrypick", () => main.OpenPicker(Native.GetForegroundWindow()));
        On("itraknew", () => Runner.OnHands(() => ITrak.NewLog(true)));
        On("endnow", () => Runner.OnHands(EndNow));
        On("repeatlog", RepeatLast);
        On("incident", Incidents.Show);
        On("start", () => Runner.OnHands(Shift.Start));
        On("end", () => Runner.OnHands(Shift.End));
        On("savelayout", () => Runner.OnHands(Shift.SaveLayout));
        On("restorelayout", () => Runner.OnHands(() => Shift.RestoreLayout()));
        On("sdslogout", () => Runner.OnHands(Sds.Logout));
        On("alertclear", () => Runner.OnHands(AlertGrid.Clear));
        On("wininfo", () => Runner.OnHands(Shift.WindowInfo));
        Apps.Load();
        Break.Watch();
        CapsGuard.Sync();
    }

    /// <summary>Ctrl+Alt+Shift+E: End Time Now in the open daily log.</summary>
    private static void EndNow()
    {
        var f = ITrak.LoadFields();
        if (f is null || !f.ContainsKey("EndNowX"))
        {
            Toast.Show("End Time's Now button isn't taught yet: press " + Hotkeys.LabelOf("entryteach") + " to teach it.", 4000);
            return;
        }
        var ents = ITrak.EntryWins();
        var act = Native.GetForegroundWindow();
        IntPtr win = IntPtr.Zero;
        if (ents.Contains(act))
            win = act;
        else
        {
            long.TryParse(WinIniStore.Instance.Read(Path.Combine(Hands.Data.Paths.Data, "last used.ini"), "Break", "Win", "0").Trim(), out var bw);
            if (bw != 0 && ents.Contains(new IntPtr(bw)))
                win = new IntPtr(bw);
            else if (ents.Count == 1)
                win = ents[0];
        }
        if (win == IntPtr.Zero)
        {
            Toast.Show("Click the daily log first, then press " + Hotkeys.LabelOf("endnow") + " again.", 3000);
            return;
        }
        if (!Hands.Activate(win, 2000))
            return;
        var (ox, oy) = Hands.Mouse();
        if (Hands.Spot(win, f["EndNowX"], f["EndNowY"], f["W"], f["H"], out var x, out var y) && Hands.OnScreen(x, y))
        {
            Hands.ClickAt(x, y);
            Hands.MoveMouse(ox, oy);
            Hands.Activity("End Time Now clicked by " + Hotkeys.LabelOf("endnow"));
        }
        else
            Toast.Show("The End Time Now spot is outside the daily log window.", 3000);
    }

    /// <summary>Ctrl+Alt+Shift+R: the last full-entry log again, in a new daily log.</summary>
    private static void RepeatLast()
    {
        if (ITrak.LastRun is not { } e)
        {
            Toast.Show("No log to repeat yet: make one with a code word, the call pad or " + Hotkeys.LabelOf("entrypick") + " first.", 3500);
            return;
        }
        Hands.Activity("Repeat last log: " + e.Name);
        var again = e with { UseOpen = false };
        Runner.OnHands(() => ITrak.RunEntry(again, Environment.TickCount64));
    }
}

/// <summary>Quick notes (Ctrl+Alt+Q adds, Ctrl+Alt+O shows): Documents\Quick Notes.md, a heading per day.</summary>
internal static class Notes
{
    public static string File => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Quick Notes.md");
    private static string Backup => Path.Combine(Hands.Data.Paths.Data, "Quick Notes (this PC).md");
    private static Window? _win;
    private static TextBox? _text;

    /// <summary>Adds a note under today's date. False when the file can't be used.</summary>
    public static bool SaveNote(string file, string note, DateTime now)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            var header = "## " + now.ToString("yyyy-MM-dd (ddd)", System.Globalization.CultureInfo.InvariantCulture);
            var existing = System.IO.File.Exists(file) ? System.IO.File.ReadAllText(file) : "";
            var entry = "";
            if (!existing.Contains(header))
                entry += (existing == "" ? "" : "\n") + header + "\n";
            entry += "- " + now.ToString("HH:mm") + "  " + note + "\n";
            JournalWriter.Append(file, entry);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static void Add()
    {
        var ans = Runner.Ask("Type your note. Start with a tag like #todo, #incident or #idea:", "Quick Note", "");
        if (ans is null || ans.Trim() == "")
            return;
        var note = ans.Trim();
        if (SaveNote(File, note, DateTime.Now))
        {
            Toast.Show("Note saved", 1000);
            Refresh();
            return;
        }
        if (SaveNote(Backup, note, DateTime.Now))
            Toast.Box("OneDrive isn't running, so Quick Notes.md couldn't be opened.\n\nYour note was saved on this PC instead:\n" + Backup, "Quick Note");
        else
        {
            try { Clipboard.SetText(note); } catch (System.Runtime.InteropServices.COMException) { }
            Toast.Box("Couldn't save the note anywhere, so it's on the clipboard. Paste it somewhere safe.", "Quick Note");
        }
    }

    private static void MergeBackup()
    {
        if (!System.IO.File.Exists(Backup))
            return;
        try
        {
            var text = System.IO.File.ReadAllText(Backup);
            if (text.Trim(' ', '\r', '\n') != "")
                JournalWriter.Append(File, "\n" + text.Trim('\r', '\n') + "\n");
            System.IO.File.Delete(Backup);
            Hands.Activity("Quick notes: moved the notes saved on this PC into Quick Notes.md");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    public static void Show()
    {
        MergeBackup();
        if (_win is null)
        {
            _win = new Window
            {
                Title = "Quick notes", Width = 640, Height = 520, WindowStartupLocation = WindowStartupLocation.CenterScreen,
                FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
            };
            _win.SetResourceReference(Window.BackgroundProperty, "Surface");
            var root = new DockPanel { Margin = new Thickness(16) };
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
            DockPanel.SetDock(buttons, Dock.Bottom);
            buttons.Children.Add(Ui.MakeButton("Add a note", (_, _) => Add(), on: true));
            var np = Ui.MakeButton("Open in Notepad", (_, _) =>
            {
                _win.Hide();
                try { Process.Start(new ProcessStartInfo("notepad.exe", "\"" + File + "\"") { UseShellExecute = false }); } catch (Exception) { }
            });
            np.Margin = new Thickness(8, 0, 0, 0);
            buttons.Children.Add(np);
            root.Children.Add(buttons);
            _text = Ui.Input("", multiLine: true, mono: true, size: 13);
            _text.IsReadOnly = true;
            _text.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            root.Children.Add(_text);
            _win.Content = root;
            _win.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) _win.Hide(); };
            _win.Closing += (_, e) => { e.Cancel = true; _win.Hide(); };
        }
        Refresh();
        _win.Show();
        _win.Activate();
    }

    private static void Refresh()
    {
        if (_text is null)
            return;
        string text;
        try { text = System.IO.File.ReadAllText(File); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { text = "(No notes yet. " + Hotkeys.LabelOf("quicknote") + " adds one.)"; }
        _text.Text = text.Replace("\r\n", "\n");
        _text.ScrollToEnd();
    }
}

/// <summary>Ctrl+Alt+H: every code word, login, stamp and shortcut key on one sheet.</summary>
internal static class CheatSheet
{
    public static void Show()
    {
        var d = AppData.Load();
        var set = TemplateParser.Load(d.Paths, d.Settings);
        var pfx = KeyHook.Prefix();
        var ini = WinIniStore.Instance;
        var forms = new List<(string, string)>();
        var quick = new List<(string, string)>();
        foreach (var t in set.Templates)
        {
            var row = (Picker.Typed(t.Trigger, pfx), t.Title + (t.Repeat ? "  (adds more)" : "") + (t.Source == "mine" ? "  (mine)" : ""));
            (t.IsForm ? forms : quick).Add(row);
        }
        var lu = ini.Read(d.Paths.Settings, "User", "LoginUser", "").Trim();
        if (lu != "")
            quick.Add((Picker.Typed(ini.Read(d.Paths.Settings, "User", "LoginTrigger", "").Trim(), pfx), "Login: " + lu));
        for (int i = 1; i <= 9; i++)
        {
            var u = ini.Read(d.Paths.Settings, "Login" + i, "User", "").Trim();
            var tr = ini.Read(d.Paths.Settings, "Login" + i, "Trigger", "").Trim();
            var w = ini.Read(d.Paths.Settings, "Login" + i, "Window", "").Trim();
            if (u != "" && tr != "")
                quick.Add((Picker.Typed(tr, pfx), "Login: " + u + (w != "" ? "  (only in " + w + ")" : "")));
        }
        var stamps = new List<(string, string)> { (Picker.Typed(";t", pfx), "time"), (Picker.Typed(";dd", pfx), "date"), (Picker.Typed(";dt", pfx), "date and time") };
        var keys = Hotkeys.Defs.Select(h => (Hotkeys.Label(Hotkeys.KeyOf(h)), h.Label)).ToList();

        var win = new Window
        {
            Title = "Shortcut cheat sheet", Width = 1120, Height = 760, WindowStartupLocation = WindowStartupLocation.CenterScreen,
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
        };
        win.SetResourceReference(Window.BackgroundProperty, "Surface");
        var page = new StackPanel { Margin = new Thickness(24, 16, 24, 16) };
        page.Children.Add(Ui.Header("Watchlog shortcuts", "Can't remember one? " + Hotkeys.LabelOf("find") + " finds a template by name, first letters or any word (Ctrl+P pins). Forms: Tab = next box, Enter = insert, Esc = cancel."));
        var cols = new Grid();
        for (int i = 0; i < 3; i++)
            cols.ColumnDefinitions.Add(new ColumnDefinition());
        StackPanel Col(int i) { var s = new StackPanel { Margin = new Thickness(0, 0, 24, 0) }; Grid.SetColumn(s, i); cols.Children.Add(s); return s; }
        void Sec(StackPanel s, string title, List<(string K, string V)> rows)
        {
            if (rows.Count == 0)
                return;
            var h = Ui.Text(title, 12, FontWeights.Bold, "Accent");
            h.Margin = new Thickness(0, 12, 0, 6);
            s.Children.Add(h);
            foreach (var (k, v) in rows)
            {
                var row = new DockPanel { Margin = new Thickness(0, 2, 0, 2) };
                var kt = Ui.Text(k, 13, FontWeights.Bold, "Accent", wrap: false);
                kt.FontFamily = new FontFamily("Consolas");
                kt.Width = 130;
                row.Children.Add(kt);
                row.Children.Add(Ui.Text(v, 13));
                s.Children.Add(row);
            }
        }
        var c1 = Col(0); var c2 = Col(1); var c3 = Col(2);
        Sec(c1, "FORMS", forms);
        Sec(c2, "QUICK TEMPLATES AND LOGINS", quick);
        Sec(c2, "STAMPS", stamps);
        Sec(c3, "SHORTCUT KEYS", keys);
        // a column with nothing in it takes no room (with few code words the first one is empty)
        foreach (var (col, i) in new[] { c1, c2, c3 }.Select((c, i) => (c, i)))
            if (col.Children.Count == 0)
                cols.ColumnDefinitions[i].Width = new GridLength(0);
        page.Children.Add(cols);
        page.Children.Add(Ui.Text("Templates: " + set.MainFile + (set.WordingVersion != "" ? ", wording " + set.WordingVersion : "") + "   Settings: " + d.Paths.Home, 11.5, brush: "TextDim"));
        win.Content = new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        win.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) win.Close(); };
        win.Show();
        win.Activate();
    }
}

/// <summary>App switching (Ctrl+Alt+letter): switch to the app, minimize it if it's already in front, or open it.</summary>
internal static class Apps
{
    private static AppData D => Hands.Data;

    public static void Load()
    {
        var ini = WinIniStore.Instance;
        var taken = "PXR";
        foreach (var d in Hotkeys.Defs)
        {
            var m = System.Text.RegularExpressions.Regex.Match(Hotkeys.KeyOf(d).TrimStart('$', '~', '*').ToLowerInvariant(), @"^\^!([a-z])$");
            if (m.Success)
                taken += m.Groups[1].Value.ToUpperInvariant();
        }
        // your own [AppN]; none of your own = the team's list
        var file = D.Paths.Settings;
        bool own = false;
        for (int i = 1; i <= 9; i++)
            if (ini.Read(file, "App" + i, "Name", "").Trim() != "")
                own = true;
        var team = D.Paths.TeamSettings(D.Settings);
        if (!own && team != "" && System.IO.File.Exists(team))
            file = team;
        var list = new List<Hotkeys.AppKey>();
        var named = "|";
        for (int i = 1; i <= 9; i++)
        {
            var sec = "App" + i;
            var name = ini.Read(file, sec, "Name", "").Trim();
            if (name == "")
                continue;
            named += name + "|";
            var key = ini.Read(file, sec, "Key", "").Trim();
            if (key == "" || key.Equals("none", StringComparison.OrdinalIgnoreCase))
                continue;
            if (key.Length != 1 || taken.Contains(key, StringComparison.OrdinalIgnoreCase))
                continue;
            var win = ini.Read(file, sec, "Window", "").Trim();
            var path = ini.Read(file, sec, "Path", "").Trim();
            list.Add(new Hotkeys.AppKey(key, name, win, path, () => SwitchTo(name, win, path)));
            taken += key.ToUpperInvariant();
        }
        var exe = Shift.BrowserExe();
        foreach (var (name, key, win, path) in new[]
        {
            ("Teams", "T", "ahk_exe ms-teams.exe", "msteams:"),
            ("Outlook", "U", "ahk_exe olk.exe", @"shell:AppsFolder\Microsoft.OutlookForWindows_8wekyb3d8bbwe!Microsoft.OutlookforWindows"),
            ("Spotify", "Y", "ahk_exe Spotify.exe", "spotify:"),
            (Shift.BrowserName(), "G", "ahk_exe " + exe, exe),
        })
        {
            if (named.Contains("|" + name + "|") || taken.Contains(key))
                continue;
            list.Add(new Hotkeys.AppKey(key, name, win, path, () => SwitchTo(name, win, path)));
            taken += key;
        }
        Hotkeys.Apps = list;
    }

    private static void OfferLogin(string name)
    {
        if (Logins.ForFront() is not { } rec)
            return;
        if (Shift.Ask("Log in to " + name + " as " + rec.User + "?\n\nOnly say yes on the login screen.", "Watchlog"))
            Logins.Type(Picker.Typed(rec.Trig, KeyHook.Prefix()), rec.User, rec.Win, rec.Pw, rec.Remind);
    }

    public static void SwitchTo(string name, string match, string runTarget)
    {
        Runner.Count("", 0, "Switch to " + name, 1);
        var wins = match != "" ? Hands.Windows(match) : new List<IntPtr>();
        if (wins.Count > 0)
        {
            var fore = Native.GetForegroundWindow();
            if (wins.Contains(fore))
                Win.Minimize(fore);
            else
            {
                if (Win.Minimized(wins[0]))
                    Win.Restore(wins[0]);
                Hands.Activate(wins[0], 2000);
                if (Shift.IsBally(runTarget) && Native.GetForegroundWindow() == wins[0])
                    OfferLogin(name);
            }
            return;
        }
        if (runTarget == "")
            return;
        if (System.Text.RegularExpressions.Regex.IsMatch(runTarget, @"^[a-zA-Z][a-zA-Z0-9+.-]+:(?!\\)"))
        {
            try { Process.Start(new ProcessStartInfo(runTarget) { UseShellExecute = true }); }
            catch (Exception) { Toast.Box("Couldn't open " + name + " with:\n" + runTarget + "\n\nCheck its Path in settings.ini", "Watchlog"); }
            return;
        }
        var path = Shift.Resolve(runTarget);
        if (runTarget.Contains('\\') && (path == "" || !System.IO.File.Exists(path)))
        {
            Toast.Box(name + " wasn't found here:\n" + runTarget + "\n\nCheck its Path in settings.ini", "Watchlog");
            return;
        }
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true, WorkingDirectory = System.IO.Path.GetDirectoryName(path) ?? "" }); }
        catch (Exception) { return; }
        if (Shift.IsBally(runTarget))
        {
            var w = match != "" ? match : Shift.DefaultStartWindow(path);
            var h = w != "" ? Win.Wait(() => Hands.Windows(w).FirstOrDefault(), 30000, 250) : IntPtr.Zero;
            if (h != IntPtr.Zero)
            {
                Thread.Sleep(2000);
                Hands.Activate(h, 3000);
                if (Native.GetForegroundWindow() == h)
                    OfferLogin(name);
            }
        }
    }
}

/// <summary>Caps Lock guard: plain Caps Lock can't turn it on by accident (Shift+Caps Lock does) and clears Alert Grid when it would do nothing. A red tag shows while it's on.</summary>
internal static class CapsGuard
{
    private static Window? _tag;
    private static System.Windows.Threading.DispatcherTimer? _timer;
    private static bool _was;

    public static bool On => WinIniStore.Instance.Read(Path.Combine(Hands.Data.Paths.Data, "last used.ini"), "Caps", "Guard", "1").Trim() != "0";
    public static void Set(bool on) { WinIniStore.Instance.Write(Path.Combine(Hands.Data.Paths.Data, "last used.ini"), "Caps", "Guard", on ? "1" : "0"); Sync(); }
    private static bool Clears() => !System.Text.RegularExpressions.Regex.IsMatch(
        Hands.Data.Cfg("AlertGrid", "CapsLockClears", Runner.ModuleDefault("CapsLockClears") ? "yes" : "no").Trim().ToLowerInvariant(), "^(no|off|0|false)$");

    /// <summary>True when the key press was dealt with here (swallow it).</summary>
    public static bool Handle()
    {
        if (!On)
            return false;
        bool capsOn = (Hands.CapsState() & 1) != 0;
        if (Hands.KeyDown(0x10))
            return capsOn;          // Shift+Caps Lock turns it on (and keeps it on)
        if (capsOn)
            return false;           // plain Caps Lock turns it off
        if (Clears() && AlertGrid.Taught() != "" && AlertGrid.Window() != IntPtr.Zero)
            Runner.OnHands(AlertGrid.Clear);
        else
            Toast.Show("Hold Shift and press Caps Lock to turn it on", 1500);
        return true;
    }

    /// <summary>Starts or stops the red tag check (every 150 ms, only while the guard is on).</summary>
    public static void Sync()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            if (On)
            {
                _timer ??= new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
                _timer.Tick -= Check;
                _timer.Tick += Check;
                _timer.Start();
            }
            else
            {
                _timer?.Stop();
                Check(null, EventArgs.Empty);
            }
        });
    }

    private static void Check(object? s, EventArgs e)
    {
        bool on = On && (Hands.CapsState() & 1) != 0;
        if (on && !_was)
        {
            _tag ??= BuildTag();
            var wa = SystemParameters.WorkArea;
            _tag.Left = SystemParameters.PrimaryScreenWidth - 220;
            _tag.Top = 8;
            _tag.Show();
        }
        else if (!on && _was)
            _tag?.Hide();
        _was = on;
    }

    private static Window BuildTag()
    {
        var w = new Window
        {
            WindowStyle = WindowStyle.None, AllowsTransparency = false, ShowInTaskbar = false, Topmost = true, ShowActivated = false,
            ResizeMode = ResizeMode.NoResize, Width = 200, Height = 40, Background = new SolidColorBrush(Color.FromRgb(0xC0, 0, 0)),
            Content = new TextBlock { Text = "CAPS LOCK ON", Foreground = Brushes.White, FontSize = 18, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            WindowStartupLocation = WindowStartupLocation.Manual,
        };
        w.SourceInitialized += (_, _) =>
        {
            var h = new System.Windows.Interop.WindowInteropHelper(w).Handle;
            Native.SetClickThrough(h);
        };
        return w;
    }
}
