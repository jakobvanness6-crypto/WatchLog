using System.IO;
using System.Text;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// Tray > Advanced > Copy a problem report: what someone helping needs to know, as text on the clipboard.
/// No passwords, no log text, no folder or user names: versions, what is taught and the last lines of the activity log.
/// </summary>
internal static class ProblemReport
{
    public static void Copy()
    {
        var d = Hands.Data = AppData.Load();
        var sb = new StringBuilder();
        void L(string s) => sb.AppendLine(s);
        L("WATCHLOG PROBLEM REPORT  (" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ")");
        L("Watchlog " + Updater.Text + (Install.IsInstalledCopy ? ", installed copy" : ", running from a folder"));
        L("Windows " + Environment.OSVersion.Version + ", screen scaling " + (int)Math.Round(Hands.ScreenDpi() / 96.0 * 100) + "%");
        var (words, problem) = Safety.State(d);
        L("Code words: " + (KeyHook.On ? "on" : "off") + ", " + words + " in the templates" + (problem != "" ? "  (" + problem.Split('(')[0].Trim() + ")" : ""));
        L("Old AutoHotkey Watchlog found: " + (FirstRun.OldWatchlog ? "yes" : "no") + "; files in the AutoHotkey folder: " + (FirstRun.InAutoHotkeyFolder(d.Paths) ? "yes" : "no"));
        L("Team folder: " + (d.Cfg("Templates", "Shared", "").Trim() != "" ? "set" : "not set") + "; start with Windows: " + (Startup.IsOn() ? "on" : "off"));
        ITrak.LoadClicks(out var isrc);
        L("Taught: Alert Grid " + (AlertGrid.Taught() == "" ? "no" : AlertGrid.Taught()) + ", iTrak click " + (isrc == "" ? "no" : isrc) + ", daily log fields " + (ITrak.LoadFields() is null ? "no" : "yes"));
        var logins = Logins.All();
        L("Logins: " + logins.Count + ", with a saved password here: " + logins.Count(l => Logins.HasPassword(l.User)));
        var taken = Hotkeys.Defs.Where(h => h.Run is not null && !h.Registered).Select(h => Hotkeys.Label(Hotkeys.KeyOf(h))).ToList();
        L("Shortcut keys another program holds: " + (taken.Count == 0 ? "none" : string.Join(", ", taken)));
        L("");
        L("Last lines of the activity log:");
        try
        {
            var path = Path.Combine(d.Paths.Data, "activity.log");
            if (File.Exists(path))
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var sr = new StreamReader(fs, Encoding.UTF8);
                var lines = sr.ReadToEnd().Split('\n').Select(x => x.TrimEnd('\r')).Where(x => x != "").TakeLast(30);
                var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                foreach (var line in lines)
                    L(line.Replace(profile, "~").Replace(Environment.UserName, "<user>"));
            }
        }
        catch (Exception ex)
        {
            L("(couldn't read it: " + ex.Message + ")");
        }
        System.Windows.Clipboard.SetText(sb.ToString());
        Toast.Box("A problem report is on the clipboard. Paste it into a message (Ctrl+V).\n\nIt has versions, what's taught and the last lines of the activity log. It has no passwords, no log text and no user or folder names.", "Problem report");
    }
}
