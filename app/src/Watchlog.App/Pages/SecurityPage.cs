using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Watchlog.Core;

namespace Watchlog.App.Pages;

/// <summary>
/// Security and status (ShowSecurity and SecurityReport in Watchlog.ahk): everything the
/// tool keeps, where it is and what it never keeps, checked live on this PC. Copy report
/// puts it on the clipboard, to send to IT or a supervisor. It never shows a password.
/// </summary>
public sealed class SecurityPage : IPage
{
    public event EventHandler? Changed { add { } remove { } }
    public bool AutoRefresh => false;

    public UIElement Build(AppData d, MainWindow window)
    {
        var report = Report(d);
        var page = new StackPanel { MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left };
        page.Children.Add(Ui.Header("Security and status", "What Watchlog keeps on this PC, where it is, and what it never keeps. Checked just now."));
        var box = Ui.Input(report, multiLine: true, mono: true, size: 12.5);
        box.IsReadOnly = true;
        box.MinHeight = 480;
        page.Children.Add(Ui.Card(box));
        var status = Ui.Text("", 13, brush: "TextDim");
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        bar.Children.Add(Ui.MakeButton("Copy report", (_, _) =>
        {
            try
            {
                Clipboard.SetText(report);
                status.Text = "Copied. Paste it into an email or a chat for IT or a supervisor.";
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException)
            {
                status.Text = "Couldn't reach the clipboard just now. Try again.";
            }
        }, on: true));
        bar.Children.Add(Ui.MakeButton("Check again", (_, _) => window.Refresh()));
        page.Children.Add(bar);
        page.Children.Add(status);
        return page;
    }

    private static bool PasswordInSettings(AppData d)
    {
        var ini = WinIniStore.Instance;
        var f = d.Paths.Settings;
        if (ini.Read(f, "User", "LoginPassword", "").Trim() != "")
            return true;
        for (int i = 1; i <= 9; i++)
            if (ini.Read(f, "Login" + i, "Password", "").Trim() != "")
                return true;
        return false;
    }

    public static string Report(AppData d)
    {
        const string nl = "\r\n";
        var r = new System.Text.StringBuilder();
        var me = Environment.ProcessPath ?? "";
        var home = d.Paths.Home;
        var data = d.Paths.Data;
        void L(string s = "") => r.Append(s).Append(nl);

        L("WATCHLOG PREVIEW 4.0 preview " + Updater.Mine + "  -  security and status");
        L("Copyright Jakob Blair Vanness. Used by permission only.");
        L($"Checked {DateTime.Now:yyyy-MM-dd HH:mm} on {Environment.MachineName}, Windows user {Environment.UserName}");
        L("Program:   " + me);
        L("OneDrive:  " + (!home.Contains("OneDrive", StringComparison.OrdinalIgnoreCase) ? "the Watchlog folder isn't in OneDrive"
            : Process.GetProcessesByName("OneDrive").Length > 0 ? "running, so this PC gets changes as they sync" : "NOT running, so this PC may have older files"));

        L();
        L("PASSWORDS");
        L("  Kept in Windows Credential Manager on this PC only, saved as \"Watchlog: <username>\".");
        L("  Never written to a file, never synced, never in the shift journal or the activity log.");
        L("  Each PC asks once. Removing a login in Logins deletes its password from this PC.");
        var logins = Logins.All();
        if (logins.Count == 0)
            L("    No logins set up.");
        foreach (var l in logins)
            L("    " + l.Trig.PadRight(10) + " " + l.User.PadRight(22)
                + (Logins.HasPassword(l.User) ? "saved on this PC" : "not saved yet (asks the first time)")
                + (l.Win != "" ? ", only works in " + l.Win : ", works in ANY program (no window set)"));
        L("  settings.ini: " + (PasswordInSettings(d) ? "HAS A PASSWORD TYPED IN IT. Open Logins, press Save and it's removed." : "no passwords in it (checked just now)"));

        var set = TemplateParser.Load(d.Paths, d.Settings);
        var shared = d.Cfg("Templates", "Shared", "").Trim(' ', '\t', '"');
        L();
        L("TEMPLATES  (wording only)");
        L(shared != "" ? "  Team file:  " + shared : "  templates.txt in the Watchlog folder");
        L("  " + set.Templates.Count(t => !t.Source.EndsWith("my-templates.txt", StringComparison.OrdinalIgnoreCase)) + " templates"
            + (set.WordingVersion != "" ? ", wording version " + set.WordingVersion : ""));
        var mine = set.Templates.Count(t => t.Source.EndsWith("my-templates.txt", StringComparison.OrdinalIgnoreCase));
        L("  Your own: " + (mine > 0 ? mine + " in my-templates.txt" : "none (my-templates.txt)"));

        var save = d.Cfg("Journal", "Save", "full").Trim().ToLowerInvariant();
        int.TryParse(d.Cfg("Journal", "KeepDays", "30").Trim(), out var keep);
        var files = d.Paths.JournalFolders.Where(Directory.Exists).SelectMany(f => Directory.GetFiles(f)).ToList();
        L();
        L("SHIFT JOURNAL  (a copy of each log you insert, for your shift summary)");
        L("  Saves:   " + (save == "off" ? "nothing (turned off)" : save == "counts" ? "the time and template name only, no log text" : "the time, template name and full log text"));
        foreach (var f in d.Paths.JournalFolders)
            L("  Folder:  " + f);
        L("  Kept:    " + (keep > 0 ? keep + " days, then deleted automatically" : "until you delete them (no limit set)"));
        L("  Now:     " + files.Count + " shift file(s)");

        L();
        L("EVERYTHING ELSE IT KEEPS");
        L("  settings.ini    login shortcuts and usernames, app paths and journal options. No passwords.");
        L("  Last used       " + Path.Combine(data, "last used.ini"));
        L("                  the last value typed in boxes that remember one (like the bay), this PC only");
        L("  Quick notes     " + Notes.File);
        L("                  only what you type with Ctrl+Alt+Q, kept until you delete it");
        L("  Window layout   " + Path.Combine(data, "layout.ini"));
        L("                  where your windows were (program name, position, size), numbers only, this PC only");
        L("  Time saved      " + d.Paths.TimeSaved);
        L("                  counts only (logs, logins, keystrokes saved per day), never log text");
        L("  Activity log    " + Path.Combine(data, "activity.log"));
        L("                  what the tool did and when, this PC only, never passwords or log text");
        L("  Backups         " + Path.Combine(data, "Backups"));
        L("                  a daily copy of your templates, settings and taught clicks (last 14), never passwords");
        L(@"  Registry        the time of the last login per username, for the log-in-again reminder");
        L(@"                  (HKEY_CURRENT_USER\Software\Watchlog)");

        L();
        L("WHAT IT NEVER DOES");
        L("  It makes no internet connections and sends nothing anywhere itself. Files reach other PCs");
        L("  only through your own OneDrive and SharePoint sync, under your Microsoft 365 permissions.");
        L("  (Start of shift opens your work websites in the browser, the same as clicking their links.)");
        L("  It watches the keyboard only for its own code words, shortcuts and autocorrect words. It does");
        L("  not keep what you type: nothing is saved except the logs you insert (journal), your notes,");
        L("  your counts and the activity log above.");
        L("  It types a password only when you type that login's shortcut, never in the template");
        L("  finder or the Settings page.");

        var conflicts = Directory.Exists(home) ? Directory.GetFiles(home, "settings-*.ini").Select(Path.GetFileName).ToList() : new List<string?>();
        if (conflicts.Count > 0)
        {
            L();
            L("TO CHECK");
            L("  OneDrive made copies of settings.ini: " + string.Join(", ", conflicts) + ". Compare them with settings.ini, then delete them.");
        }
        L();
        L("Start with Windows: " + (Startup.IsOn() ? "on" : "off"));
        return r.ToString();
    }
}
