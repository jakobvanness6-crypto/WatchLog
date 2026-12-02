using System.IO;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// Templates that can't quietly disappear. A copy of the last templates.txt that worked is kept on this PC
/// (%LOCALAPPDATA%\Watchlog\templates (last good copy).txt). If templates.txt goes missing or comes back empty,
/// that copy is put back by itself; if there isn't one, Home says so loudly and offers the built-in templates
/// or a restore from a backup.
/// </summary>
internal static class Safety
{
    public static string LastGood => Path.Combine(Hands.Data.Paths.Data, "templates (last good copy).txt");

    /// <summary>The state of the templates this PC reads: how many code words, and what's wrong when none.</summary>
    public static (int CodeWords, string Problem) State(AppData d)
    {
        try
        {
            var set = TemplateParser.Load(d.Paths, d.Settings);
            if (set.Templates.Count > 0)
                return (set.Templates.Count, "");
            if (set.Problems.Count > 0 && !File.Exists(set.MainFile))
                return (0, "Watchlog can't find a templates file (" + set.MainFile + ").");
            return (0, "The templates file has no code words in it (" + set.MainFile + ").");
        }
        catch (Exception ex)
        {
            return (0, "The templates file can't be read: " + ex.Message);
        }
    }

    /// <summary>Keeps the last good copy up to date, and puts it back by itself when the file is gone. Never throws.</summary>
    public static void Check()
    {
        try
        {
            var d = Hands.Data;
            var own = d.Paths.Templates;
            var (n, _) = State(d);
            if (n > 0)
            {
                // the file that works now is the new last good copy (only your own file, not the team's)
                if (File.Exists(own) && new FileInfo(own).Length > 0)
                {
                    var last = LastGood;
                    if (!File.Exists(last) || File.GetLastWriteTimeUtc(last) != File.GetLastWriteTimeUtc(own) || new FileInfo(last).Length != new FileInfo(own).Length)
                    {
                        Directory.CreateDirectory(d.Paths.Data);
                        File.Copy(own, last, true);
                        File.SetLastWriteTimeUtc(last, File.GetLastWriteTimeUtc(own));
                    }
                }
                return;
            }
            // nothing works: put the last good copy back when your own templates.txt is missing or empty
            if (File.Exists(LastGood) && (!File.Exists(own) || new FileInfo(own).Length == 0))
            {
                var shared = d.Cfg("Templates", "Shared", "").Trim(' ', '\t', '"');
                if (shared != "" && File.Exists(shared))
                    return;     // the team's file is in use; its owner fixes that one
                Directory.CreateDirectory(d.Paths.Home);
                File.Copy(LastGood, own, true);
                Hands.Data = AppData.Load();
                Hands.Activity("templates.txt was missing or empty: put back the last good copy");
                Toast.Show("Your templates.txt was missing. Watchlog put back the last good copy.", 5000);
            }
        }
        catch (Exception ex)
        {
            Hands.Activity("Templates check: " + ex.Message);
        }
    }

    /// <summary>Puts the templates built into the app in place (the old file is kept beside it).</summary>
    public static bool UseBuiltIn()
    {
        try
        {
            var own = Hands.Data.Paths.Templates;
            Directory.CreateDirectory(Hands.Data.Paths.Home);
            if (File.Exists(own))
                File.Copy(own, own + ".before built-in " + DateTime.Now.ToString("yyyy-MM-dd HHmmss"), true);
            var ok = FirstRun.WriteBuiltIn("templates.txt", own, overwrite: true);
            Hands.Data = AppData.Load();
            Hands.Activity("Put the built-in templates.txt in " + Hands.Data.Paths.Home);
            return ok;
        }
        catch (Exception ex)
        {
            Hands.Activity("Couldn't put the built-in templates in place: " + ex.Message);
            return false;
        }
    }
}
