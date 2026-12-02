using System.Diagnostics;
using System.IO;
using System.Windows.Interop;
using Watchlog.Core;
using WF = System.Windows.Forms;

namespace Watchlog.App;

/// <summary>
/// The tray icon and its menu (BuildTrayMenu in Watchlog.ahk). One click opens
/// the home window; the menu is rebuilt each time it opens, so the shortcut
/// keys shown are the current ones. Items for things the new app does not do
/// yet are left out rather than shown dead.
/// </summary>
internal static class Tray
{
    private static WF.NotifyIcon? _icon;
    private static MainWindow? _main;
    private static bool _paused;

    private static IIniStore Ini => WinIniStore.Instance;
    private static string Settings => Hands.Data.Paths.Settings;

    public static void Start(MainWindow main)
    {
        if (_icon is not null)
            return;
        _main = main;
        var menu = new WF.ContextMenuStrip();
        menu.Opening += (_, _) => Build(menu);
        _icon = new WF.NotifyIcon
        {
            Text = "Watchlog",
            Visible = true,
            ContextMenuStrip = menu,
            Icon = Environment.ProcessPath is { } p ? System.Drawing.Icon.ExtractAssociatedIcon(p) : System.Drawing.SystemIcons.Application,
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == WF.MouseButtons.Left)
                main.GoTo("home");
        };
    }

    /// <summary>The words that show when the mouse rests on the icon (63 characters at most).</summary>
    public static void SetStatus(string text)
    {
        if (_icon is not null)
            _icon.Text = text.Length > 63 ? text[..63] : text;
    }

    public static void Stop()
    {
        PauseTag.Show(false);
        if (_icon is null)
            return;
        _icon.Visible = false;
        _icon.Dispose();
        _icon = null;
    }

    private static void Add(WF.ToolStripItemCollection items, string text, Action act, bool check = false)
    {
        var it = new WF.ToolStripMenuItem(text) { Checked = check };
        it.Click += (_, _) =>
        {
            try { act(); }
            catch (Exception ex) { Hands.Activity("Tray: " + text + " failed: " + ex.Message); Toast.Show("Couldn't do that: " + ex.Message, 3000); }
        };
        items.Add(it);
    }

    /// <summary>A menu item for a shortcut the new app does; skipped when it doesn't.</summary>
    private static void Key(WF.ToolStripItemCollection items, string id, string text)
    {
        var d = Hotkeys.Get(id);
        if (d?.Run is null)
            return;
        Add(items, text + "  (" + Hotkeys.Label(Hotkeys.KeyOf(d)) + ")", () => d.Run!());
    }

    private static WF.ToolStripMenuItem Sub(WF.ToolStripItemCollection items, string text)
    {
        var s = new WF.ToolStripMenuItem(text);
        items.Add(s);
        return s;
    }

    private static void Build(WF.ContextMenuStrip menu)
    {
        var m = menu.Items;
        m.Clear();
        m.Add(new WF.ToolStripMenuItem("Watchlog " + Updater.Text) { Enabled = false });
        m.Add(new WF.ToolStripSeparator());
        Key(m, "home", "Watchlog home");
        Key(m, "find", "Find a template");
        Key(m, "cheat", "Cheat sheet");
        Key(m, "journal", "Shift journal");
        Key(m, "callpad", "Call pad");
        Key(m, "notes", "Quick notes");
        Key(m, "dashboard", "Shift dashboard");
        Key(m, "countsheet", "Count sheet");
        m.Add(new WF.ToolStripSeparator());
        Key(m, "start", "Start of shift");
        Key(m, "end", "End of shift (close apps)");

        var ag = Sub(m, "Alert Grid");
        Key(ag.DropDownItems, "alertclear", "Clear all alerts");
        Key(ag.DropDownItems, "alertteach", "Teach the clicks");
        Add(ag.DropDownItems, "Share my setup with the team", AlertGrid.ShareSetup);
        if (ag.DropDownItems.Count == 0)
            m.Remove(ag);

        var it = Sub(m, "iTrak");
        Key(it.DropDownItems, "itraknew", "New daily log");
        Key(it.DropDownItems, "entrypick", "Full-entry log");
        Key(it.DropDownItems, "repeatlog", "Repeat the last log");
        Key(it.DropDownItems, "endnow", "End Time Now");
        Key(it.DropDownItems, "incident", "Incident report");
        it.DropDownItems.Add(new WF.ToolStripSeparator());
        Key(it.DropDownItems, "itrakteach", "Teach the click");
        Key(it.DropDownItems, "entryteach", "Teach the daily log fields");
        Add(it.DropDownItems, "Teach the Save button", ITrak.TeachSave);
        Add(it.DropDownItems, "Teach the incident report spots", ITrak.TeachIncident);
        Add(it.DropDownItems, "Teach the audit spots", ITrak.TeachAudit);
        Add(it.DropDownItems, "Teach the audit Start spot", ITrak.TeachAuditStart);
        Add(it.DropDownItems, "Share my setup with the team", ITrak.ShareSetup);
        if (it.DropDownItems.Count == 0)
            m.Remove(it);

        var win = Sub(m, "Windows");
        Key(win.DropDownItems, "savelayout", "Save window layout");
        Key(win.DropDownItems, "restorelayout", "Put windows back");
        Add(win.DropDownItems, "Clock at the bottom left of the taskbar", () => Taskbar.SetClock(!Taskbar.ClockWanted), Taskbar.ClockWanted);
        Add(win.DropDownItems, "Hide taskbar window previews", () => Taskbar.SetPreviews(!Taskbar.PreviewsWanted), Taskbar.PreviewsWanted);
        Add(win.DropDownItems, "Caps Lock guard", () => CapsGuard.Set(!CapsGuard.On), CapsGuard.On);

        m.Add(new WF.ToolStripSeparator());
        Key(m, "editor", "Template editor");
        Add(m, "Settings", () => _main?.GoTo("settings"));
        Add(m, "Tutorial", () => Tutorial.Show(_main!));
        Add(m, "Logins and shared templates", () => _main?.GoTo("logins"));
        Add(m, "Dark look", () => SetDark(!Theme.IsDark), Theme.IsDark);
        Add(m, "Start with Windows", () => SetStartup(!Startup.IsOn()), Startup.IsOn());

        var adv = Sub(m, "Advanced");
        var a = adv.DropDownItems;
        Add(a, "Team setup...", () => _main?.GoTo("team"));
        Add(a, "Security and status", () => _main?.GoTo("security"));
        Add(a, "Activity log", () => Process.Start(new ProcessStartInfo("notepad.exe", "\"" + Path.Combine(Hands.Data.Paths.Data, "activity.log") + "\"") { UseShellExecute = true }));
        Add(a, "Make a copy to share", Share.Make);
        if (Install.IsInstalledCopy)
            Add(a, "Uninstall Watchlog...", () =>
            {
                Process.Start(new ProcessStartInfo(Startup.Me, "/uninstall") { UseShellExecute = true });
                MainWindow.ExitApp();
            });
        else
            Add(a, Install.Installed ? "Update the installed copy to this one..." : "Install Watchlog on this PC...", () => Install.Run(askStartup: true));
        Add(a, "Copy a problem report", ProblemReport.Copy);
        Add(a, "Open Watchlog folder", () => Process.Start(new ProcessStartInfo(Hands.Data.Paths.Home) { UseShellExecute = true }));
        if (FirstRun.InAutoHotkeyFolder(Hands.Data.Paths))
            Add(a, "Move my files off the AutoHotkey folder...", () => FirstRun.LeaveAutoHotkeyFolder());
        Add(a, "Check start with Windows", Startup.Check);
        Add(a, "Check for an update now", () => Updater.CheckOnStart(manual: true));
        a.Add(new WF.ToolStripSeparator());
        Add(a, "Back up my settings and templates now", Backups.Now);
        Add(a, "Restore from a backup...", Backups.Restore);
        Add(a, "Go back to the previous version...", Updater.GoBack);
        if (Updater.Skipped > 0)
            Add(a, "Offer the skipped update again (" + Updater.Display(Updater.Skipped) + ")", Updater.ClearSkipped);
        a.Add(new WF.ToolStripSeparator());
        Add(a, (_paused ? "Resume shortcuts" : "Pause all shortcuts") + "  (" + Hotkeys.LabelOf("pause") + ")", TogglePause, _paused);
        Add(a, "Restart the app  (" + Hotkeys.LabelOf("reload") + ")", Updater.Restart);

        m.Add(new WF.ToolStripSeparator());
        Add(m, "Exit Watchlog", MainWindow.ExitApp);
    }

    private static void SetDark(bool on)
    {
        Ini.Write(Settings, "Look", "Dark", on ? "yes" : "no");
        Theme.Apply(on);
        _main?.Refresh();
    }

    private static void SetStartup(bool on)
    {
        Startup.Set(on);
        Toast.Show(on ? "Watchlog will start with Windows" : "Start with Windows is off", 2000);
    }

    /// <summary>Pause all shortcut keys (the typed code words keep working until the app is closed).</summary>
    public static void TogglePause()
    {
        if (_main is null)
            return;
        _paused = !_paused;
        if (_paused)
        {
            Hotkeys.UnregisterAll();
            Hotkeys.RegisterControls(new WindowInteropHelper(_main).Handle);
        }
        else
            Hotkeys.RegisterAll(new WindowInteropHelper(_main).Handle);
        PauseTag.Show(_paused);
        Hands.Activity("Shortcuts " + (_paused ? "paused" : "resumed"));
        Toast.Show(_paused ? "Shortcut keys paused" : "Shortcut keys back on", 2000);
    }
}

/// <summary>A small amber tag at the top of the screen while the shortcut keys are paused, so nobody thinks Watchlog broke.</summary>
internal static class PauseTag
{
    private static System.Windows.Window? _tag;

    public static void Show(bool on)
    {
        System.Windows.Application.Current?.Dispatcher.Invoke(() =>
        {
            if (!on)
            {
                _tag?.Hide();
                return;
            }
            _tag ??= new System.Windows.Window
            {
                WindowStyle = System.Windows.WindowStyle.None, ShowInTaskbar = false, Topmost = true, ShowActivated = false, Focusable = false,
                ResizeMode = System.Windows.ResizeMode.NoResize, Width = 300, Height = 40,
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xB4, 0x6A, 0x00)),
                WindowStartupLocation = System.Windows.WindowStartupLocation.Manual,
                Content = new System.Windows.Controls.TextBlock
                {
                    Text = "SHORTCUTS PAUSED  (" + Hotkeys.LabelOf("pause") + " to resume)", Foreground = System.Windows.Media.Brushes.White,
                    FontSize = 14, FontWeight = System.Windows.FontWeights.Bold,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center, VerticalAlignment = System.Windows.VerticalAlignment.Center,
                },
            };
            _tag.Left = (System.Windows.SystemParameters.PrimaryScreenWidth - 300) / 2;
            _tag.Top = 8;
            _tag.Show();
        });
    }
}
