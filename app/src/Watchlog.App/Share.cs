using System.Diagnostics;
using System.IO;
using System.Windows;

namespace Watchlog.App;

/// <summary>
/// Make a copy to share (MakeShareCopy and CopyForSharing in Watchlog.ahk). Copies only what a
/// new operator needs into a new folder: the app, the templates, the guides and LaunchWork.
/// Never your settings.ini, my-templates.txt, shift journal, quick notes, activity log or passwords.
/// </summary>
internal static class Share
{
    public static void Make()
    {
        var d = Hands.Data;
        var dlg = new Microsoft.Win32.OpenFolderDialog { Title = "Pick where to put the copy (a SharePoint or Teams folder, for example). A folder called Watchlog Preview " + Updater.Mine + " is made inside it." };
        if (dlg.ShowDialog() != true)
            return;
        var outDir = Path.Combine(dlg.FolderName.TrimEnd('\\'), "Watchlog Preview " + Updater.Mine);
        if (Directory.Exists(outDir) && MessageBox.Show("There's already a copy here:\n" + outDir + "\n\nReplace the files in it?", "Make a copy to share", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;
        string copied = "", notCopied = "", warn = "";
        try
        {
            Directory.CreateDirectory(outDir);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Couldn't make the folder:\n" + outDir + "\n\n" + ex.Message, "Make a copy to share", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        // the team's wording when it's in use, so a new operator starts with the same templates
        var shared = d.Cfg("Templates", "Shared", "").Trim(' ', '\t', '"');
        var tplFrom = shared != "" && File.Exists(shared) ? shared : d.Paths.Templates;
        var launch = d.Cfg("Paths", "LaunchWork", "").Trim();
        if (launch == "")
            launch = Path.Combine(d.Paths.Documents, "LaunchWork.bat");
        if (!File.Exists(launch) && File.Exists(Path.Combine(d.Paths.Home, "LaunchWork.bat")))
            launch = Path.Combine(d.Paths.Home, "LaunchWork.bat");
        var files = new (string From, string Name)[]
        {
            (Environment.ProcessPath ?? "", "Watchlog Preview.exe"), (tplFrom, "templates.txt"),
            (Path.Combine(d.Paths.Home, "QUICK START.txt"), "QUICK START.txt"), (Path.Combine(d.Paths.Home, "README.txt"), "README.txt"),
            (Path.Combine(d.Paths.Home, "LICENCE.txt"), "LICENCE.txt"), (launch, "LaunchWork.bat"),
        };
        foreach (var (from, name) in files)
        {
            if (!File.Exists(from))
            {
                notCopied += "   " + name + "  (not found)\n";
                continue;
            }
            try
            {
                File.Copy(from, Path.Combine(outDir, name), true);
                copied += "   " + name + "\n";
            }
            catch (Exception ex)
            {
                notCopied += "   " + name + "  (" + ex.Message + ")\n";
            }
        }
        foreach (var name in new[] { "settings.ini", "my-templates.txt" })
            if (File.Exists(Path.Combine(outDir, name)))
                warn += "   " + name + "\n";
        Hands.Activity("Made a copy to share in " + outDir + ": " + copied.Replace("\n   ", ", ").Trim(' ', '\n') + " (new app)");
        var msg = "Copied to:\n" + outDir + "\n\n" + copied + (notCopied != "" ? "\nNot copied:\n" + notCopied : "")
            + "\nLeft out on purpose (they're yours):\n   settings.ini  (your logins and settings)\n   my-templates.txt  (your own templates)\n   your shift journal, quick notes and activity log\n   your passwords  (they're in Credential Manager and can't be copied)\n"
            + (warn != "" ? "\nThat folder already had these in it, from someone running Watchlog from there. Delete them before you share it:\n" + warn : "")
            + "\nA new operator copies the folder to their own PC and opens QUICK START.txt first.\n\nOpen the folder now?";
        if (MessageBox.Show(msg, "Make a copy to share", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
            Process.Start(new ProcessStartInfo(outDir) { UseShellExecute = true });
    }
}
