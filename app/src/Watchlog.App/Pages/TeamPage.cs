using System.IO;
using System.Windows;
using System.Windows.Controls;
using Watchlog.Core;

namespace Watchlog.App.Pages;

/// <summary>
/// Team setup (TeamChecks, ShowTeamSetup, PickTeamFolder, UseTeamFolder, SetUpTeamFolder,
/// TeamFolderCandidates, TeamScan and TeamSettingsStarter in Watchlog.ahk). Points this PC at
/// the team's shared folder: the wording, the team's defaults and the shared update. Your own
/// settings always win over the team's.
/// </summary>
public sealed class TeamPage : IPage
{
    public event EventHandler? Changed { add { } remove { } }
    public bool AutoRefresh => false;

    private const string ExeName = "Watchlog Preview.exe";

    public UIElement Build(AppData d, MainWindow window)
    {
        var page = new StackPanel { MaxWidth = 820, HorizontalAlignment = HorizontalAlignment.Left };
        page.Children.Add(Ui.Header("Team setup", "Points this PC at the team's shared folder: the wording, the team's defaults and the shared update. Your own settings always win over the team's."));
        var list = new StackPanel();
        foreach (var (level, text) in Checks(d))
            list.Children.Add(Ui.Note(text, warn: level != "ok"));
        page.Children.Add(Ui.Section("This PC", list));

        var status = Ui.Text("", 13, brush: "TextDim");
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        bar.Children.Add(Ui.MakeButton("Pick the team folder...", (_, _) => Pick(d, window, status), on: true));
        bar.Children.Add(Ui.MakeButton("Set up a team folder...", (_, _) => SetUp(d, window, status)));
        bar.Children.Add(Ui.MakeButton("Check again", (_, _) => window.Refresh()));
        page.Children.Add(bar);
        page.Children.Add(status);
        return page;
    }

    private static string TeamDir(AppData d)
    {
        var sh = d.Cfg("Templates", "Shared", "").Trim(' ', '\t', '"');
        return sh == "" ? "" : Path.GetDirectoryName(sh) ?? "";
    }

    private static List<(string, string)> Checks(AppData d)
    {
        var c = new List<(string, string)>();
        var sh = d.Cfg("Templates", "Shared", "").Trim(' ', '\t', '"');
        var dir = TeamDir(d);
        if (sh == "")
            c.Add(("warn", "No team folder picked yet. This PC uses its own templates.txt and its own settings. Press Pick the team folder."));
        else
        {
            c.Add(Directory.Exists(dir) ? ("ok", "Team folder reachable: " + dir)
                : ("bad", "Can't reach the team folder: " + dir + "  (is OneDrive running, and has the folder synced to this PC?)"));
            c.Add(File.Exists(sh) ? ("ok", "Team templates.txt found.") : ("bad", "templates.txt isn't in the team folder."));
            var tf = Path.Combine(dir, "team-settings.ini");
            c.Add(File.Exists(tf) ? ("ok", "team-settings.ini found: the supervisor's defaults are in use.")
                : ("warn", "No team-settings.ini yet, so the defaults built into Watchlog are used. A supervisor can make one with Set up a team folder."));
        }
        int scale = (int)Math.Round(Hands.ScreenDpi() / 96.0 * 100);
        var ag = AlertGrid.Taught();
        c.Add(ag != "" ? ("ok", "Alert Grid clear: " + (ag == "here" ? "taught on this PC" : "shared for " + scale + "% scaling") + ".")
            : ("warn", "Alert Grid clear isn't taught on this PC yet (Settings > Teach Alert Grid the clicks). Skip it if you don't use it."));
        ITrak.LoadClicks(out var isrc);
        c.Add(isrc != "" ? ("ok", "iTrak new daily log button: " + (isrc == "here" ? "taught on this PC" : "shared for " + scale + "% scaling") + ".")
            : ("warn", "iTrak spots aren't taught on this PC yet. Only needed for the full-entry logs, code words that fill the daily log, ;audit and incident reports."));
        var logins = Logins.All();
        int missing = logins.Count(l => !Logins.HasPassword(l.User));
        if (logins.Count == 0)
            c.Add(("warn", "No logins set up (Logins on the left). Passwords are saved on this PC only, so each bay asks once."));
        else
            c.Add(missing > 0 ? ("warn", missing + " of your " + logins.Count + " logins have no saved password on this PC yet. Each asks once, the first time you use it.")
                : ("ok", "All " + logins.Count + " logins have a saved password on this PC."));
        c.Add(("ok", "Screen scaling on this PC: " + scale + "%. Spots shared through the team folder only work on screens with the same scaling."));
        c.Add(("ok", "Watchlog 4.0 preview " + Updater.Mine + "."));
        return c;
    }

    /// <summary>Team folders found in OneDrive: templates.txt plus a team-settings.ini, an exe, or "Watchlog" in the name.</summary>
    public static List<string> Candidates(AppData d)
    {
        var found = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var own = d.Paths.Home.TrimEnd('\\');
        foreach (var v in new[] { "OneDriveCommercial", "OneDrive", "OneDriveConsumer" })
        {
            var root = (Environment.GetEnvironmentVariable(v) ?? "").TrimEnd('\\');
            if (root == "" || !Directory.Exists(root) || !seen.Add(root))
                continue;
            Scan(root, 0, found, own);
        }
        return found;
    }

    private static void Scan(string dir, int depth, List<string> found, string own)
    {
        if (found.Count >= 5)
            return;
        var d = dir.TrimEnd('\\');
        if (!d.Equals(own, StringComparison.OrdinalIgnoreCase) && File.Exists(Path.Combine(d, "templates.txt"))
            && (File.Exists(Path.Combine(d, "team-settings.ini")) || File.Exists(Path.Combine(d, ExeName)) || File.Exists(Path.Combine(d, "Watchlog.exe"))
                || File.Exists(Path.Combine(d, "Watchlog.ahk")) || d.Contains("Watchlog", StringComparison.OrdinalIgnoreCase)))
            found.Add(d);
        if (depth >= 2)
            return;
        try
        {
            foreach (var sub in Directory.GetDirectories(d))
                if (!Path.GetFileName(sub).StartsWith('.'))
                    Scan(sub, depth + 1, found, own);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static string? PickFolder(string title, string start)
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog { Title = title };
        if (start != "" && Directory.Exists(start))
            dlg.InitialDirectory = start;
        return dlg.ShowDialog() == true ? dlg.FolderName.TrimEnd('\\') : null;
    }

    private static void Pick(AppData d, MainWindow window, TextBlock status)
    {
        string? dir = null;
        var cands = Candidates(d);
        if (cands.Count > 0 && MessageBox.Show("Found a Watchlog team folder in your OneDrive:\n\n" + cands[0] + "\n\nUse it?", "Team setup", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            dir = cands[0];
        dir ??= PickFolder("Pick the team's shared Watchlog folder (the one with templates.txt in it)", TeamDir(d));
        if (dir is null)
            return;
        Use(d, dir, window, status);
    }

    /// <summary>Sets this PC to read the team folder (settings.ini [Templates] Shared=).</summary>
    private static bool Use(AppData d, string dir, MainWindow window, TextBlock status)
    {
        if (dir.Equals(d.Paths.Home.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("That is your own Watchlog folder. Pick the shared team folder instead.", "Team setup", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        if (!File.Exists(Path.Combine(dir, "templates.txt")))
        {
            MessageBox.Show("There's no templates.txt in:\n" + dir + "\n\nPick the folder the team shares. A supervisor starting a new team folder can use Set up a team folder first.", "Team setup", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        WinIniStore.Instance.Write(d.Paths.Settings, "Templates", "Shared", Path.Combine(dir, "templates.txt"));
        Hands.Data = AppData.Load();
        Hands.Activity("Team folder set to " + dir + " (new app)");
        window.Refresh();
        return true;
    }

    /// <summary>Supervisor: puts the team's starting files in a folder. Nothing already there is replaced.</summary>
    private static void SetUp(AppData d, MainWindow window, TextBlock status)
    {
        var dir = PickFolder("Pick the folder the team will share (a SharePoint folder added to OneDrive, for example)", "");
        if (dir is null)
            return;
        if (dir.Equals(d.Paths.Home.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("That is your own Watchlog folder. Pick a different folder to share.", "Team setup", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (MessageBox.Show("Put the team's starting files in:\n\n" + dir + "\n\ntemplates.txt (the wording you use now), team-settings.ini (to fill in) and " + ExeName + ". Files already there are not replaced.\n\nYour own settings, logins and passwords are not copied.",
                "Team setup", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        var shared = d.Cfg("Templates", "Shared", "").Trim(' ', '\t', '"');
        var tplFrom = shared != "" && File.Exists(shared) ? shared : d.Paths.Templates;
        string made = "", kept = "";
        foreach (var (from, name) in new[] { (tplFrom, "templates.txt"), (Environment.ProcessPath ?? "", ExeName) })
        {
            if (from == "" || !File.Exists(from))
                continue;
            var to = Path.Combine(dir, name);
            if (File.Exists(to))
            {
                kept += "   " + name + "\n";
                continue;
            }
            try
            {
                File.Copy(from, to);
                made += "   " + name + "\n";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Couldn't copy " + name + ":\n" + ex.Message, "Team setup", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }
        var tf = Path.Combine(dir, "team-settings.ini");
        if (File.Exists(tf))
            kept += "   team-settings.ini\n";
        else
        {
            try
            {
                File.WriteAllText(tf, Starter + "\r\n", System.Text.Encoding.Unicode);
                made += "   team-settings.ini\n";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Couldn't write team-settings.ini:\n" + ex.Message, "Team setup", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }
        Hands.Activity("Team folder set up in " + dir + " (new app)");
        var msg = "Done in:\n" + dir + "\n\n" + (made != "" ? "Added:\n" + made + "\n" : "") + (kept != "" ? "Already there, left alone:\n" + kept + "\n" : "")
            + "Open team-settings.ini there to set the team's defaults.\n\nUse this folder on this PC now?";
        if (MessageBox.Show(msg, "Team setup", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
            Use(d, dir, window, status);
    }

    /// <summary>The offer to a new operator with no team folder yet (first run only).</summary>
    public static void OfferOnFirstRun(AppData d, MainWindow window)
    {
        if (d.Cfg("Templates", "Shared", "").Trim() != "")
            return;
        var cands = Candidates(d);
        if (cands.Count > 0 && MessageBox.Show("Found a Watchlog team folder in your OneDrive:\n\n" + cands[0] + "\n\nUse it, so this PC gets the team's wording and settings? (You can change this any time under Team setup.)",
                "Watchlog team setup", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            Use(d, cands[0], window, new TextBlock());
    }

    private const string Starter = """
; =====================================================================
;  WATCHLOG - team settings
;  Set once by the supervisor, shared by every operator through this folder.
;  A line in someone's own settings.ini beats this file, and anything left
;  out uses the value built into Watchlog. Take the leading ; off a line to
;  switch it on. Watchlog reads this file every time it starts.
; =====================================================================

[Paths]
; The browser Start of shift opens and looks in: edge or chrome
;Browser=edge
; The pages Start of shift opens (FaceUrl blank = not opened)
;FaceUrl=https://itrakappprod.olgnetwork.ca/iTrak/login.aspx
;CitrixUrl=https://apps.gcgaming.com/Citrix/GCGCWeb/
;CitrixTab=Citrix|apps.gcgaming.com
;LaunchWait=20

[StartOfShift]
; The programs Start of shift opens first (up to Run9). A * means any version.
;Run1=C:\BallyTechnologies\AlertGridUI*\AlertGridUI\AlertGridUI.bat
;Run2=C:\BallyTechnologies\SDSUI*\SDSUI\SDSUI.bat
;Run3=C:\BallyTechnologies\CMPDesktop*\CMPDesktop\CMPDesktop.exe

[EndOfShift]
; The programs End of shift closes, separated by commas
;Close=outlook.exe, olk.exe, ms-teams.exe, Teams.exe, javaw.exe, CMPDesktop.exe, wfica32.exe, msedge.exe, explorer.exe

[SDS]
; Minutes after an SDS login to sign back in (0 = off)
;ResignMinutes=62

[Break]
;Minutes=60

[Journal]
;Save=full
;KeepDays=30
[Triggers]
;Prefix=;
[Layout]
;SdsWatchSeconds=120
[Look]
;Dark=no
[Forms]
;QuickInsert=no
[CallPad]
;Key=NumpadAdd
;Autocorrect=yes
[Reminder]
;Beep=no
[TimeSaved]
;SecondsPerClick=0.5
[Clock]
;Seconds=yes
;Date=yes
;Monitor=main
[Taskbar]
;PreviewClasses=TaskListThumbnailWnd
[AlertGrid]
;Pause=40
;SelectWait=120
[ITrak]
;Pause=300
;EntryWait=8000
;SaveAfterFill=no

[Modules]
; The extras, for a NEW operator who hasn't chosen yet (yes or no). People who
; already use Watchlog keep what they have, and anyone can change their own in Settings.
;CapsLockClears=no
;NumpadCall=no
;AutoEverywhere=no
;Clock=no
;Previews=no
;LayoutAfterStart=no
""";
}
