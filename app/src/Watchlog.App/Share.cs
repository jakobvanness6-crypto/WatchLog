using System.Diagnostics;
using System.IO;
using System.Windows;

namespace Watchlog.App;

/// <summary>
/// Make a copy to share (MakeShareCopy and CopyForSharing in Watchlog.ahk). Copies only what a
/// new operator needs into a new folder: the app, the templates, the READ ME and the licence.
/// Never your settings.ini, my-templates.txt, shift journal, quick notes, activity log or passwords.
/// </summary>
internal static class Share
{
    public static void Make()
    {
        var d = Hands.Data;
        var dlg = new Microsoft.Win32.OpenFolderDialog { Title = "Pick where to put the copy (a SharePoint or Teams folder, for example). A folder called Watchlog " + Updater.Text + " is made inside it." };
        if (dlg.ShowDialog() != true)
            return;
        var outDir = Path.Combine(dlg.FolderName.TrimEnd('\\'), "Watchlog " + Updater.Text);
        if (Directory.Exists(outDir) && Msg.Show("There's already a copy here:\n" + outDir + "\n\nReplace the files in it?", "Make a copy to share", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;
        string copied = "", notCopied = "", warn = "";
        try
        {
            Directory.CreateDirectory(outDir);
        }
        catch (Exception ex)
        {
            Msg.Show("Couldn't make the folder:\n" + outDir + "\n\n" + ex.Message, "Make a copy to share", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        // the team's wording when it's in use, so a new operator starts with the same templates
        var shared = d.Cfg("Templates", "Shared", "").Trim(' ', '\t', '"');
        var tplFrom = shared != "" && File.Exists(shared) ? shared : d.Paths.Templates;
        var files = new (string From, string Name)[] { (Environment.ProcessPath ?? "", "Watchlog.exe"), (tplFrom, "templates.txt") };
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
        // the guide for a new operator and the licence, from inside the app (always the ones for this version)
        foreach (var name in new[] { "READ ME - Watchlog.txt", "LICENCE.txt" })
        {
            try
            {
                if (FirstRun.WriteBuiltIn(name, Path.Combine(outDir, name), overwrite: true))
                    copied += "   " + name + "\n";
            }
            catch (Exception ex)
            {
                notCopied += "   " + name + "  (" + ex.Message + ")\n";
            }
        }
        // the old AutoHotkey guides from an earlier copy would only confuse a new operator
        foreach (var old in new[] { "QUICK START.txt", "README.txt", "LaunchWork.bat", "Watchlog Preview.exe", "READ ME - Watchlog Preview.txt" })
            try { File.Delete(Path.Combine(outDir, old)); } catch (Exception) { }
        foreach (var name in new[] { "settings.ini", "my-templates.txt" })
            if (File.Exists(Path.Combine(outDir, name)))
                warn += "   " + name + "\n";
        // the zip too, ready to send over Teams (the folder is inside it)
        string zip = "";
        try
        {
            zip = outDir.TrimEnd('\\') + ".zip";
            if (File.Exists(zip))
                File.Delete(zip);
            Toast.Show("Making the zip...", 0);
            System.IO.Compression.ZipFile.CreateFromDirectory(outDir, zip, System.IO.Compression.CompressionLevel.Optimal, includeBaseDirectory: true);
            Toast.Hide();
        }
        catch (Exception ex)
        {
            Toast.Hide();
            notCopied += "   the zip  (" + ex.Message + ")\n";
            zip = "";
        }
        Hands.Activity("Made a copy to share in " + outDir + ": " + copied.Replace("\n   ", ", ").Trim(' ', '\n'));
        var msg = "Copied to:\n" + outDir + "\n\n" + copied + (notCopied != "" ? "\nNot copied:\n" + notCopied : "")
            + "\nLeft out on purpose (they're yours):\n   settings.ini  (your logins and settings)\n   my-templates.txt  (your own templates)\n   your shift journal, quick notes and activity log\n   your passwords  (they're in Credential Manager and can't be copied)\n"
            + (warn != "" ? "\nThat folder already had these in it, from someone running Watchlog from there. Delete them before you share it:\n" + warn : "")
            + (zip != "" ? "\nThe zip is next to the folder, ready to send (over Teams, say):\n" + zip + "\n\nA new operator unzips it anywhere, opens READ ME - Watchlog.txt and then Watchlog.exe. If Windows blocks the zip: right-click it > Properties > Unblock.\n"
                : "\nZip the folder (right-click > Send to > Compressed folder) and send it.\n")
            + "\nOpen the folder now?";
        if (Msg.Show(msg, "Make a copy to share", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
            Process.Start(new ProcessStartInfo("explorer.exe", zip != "" ? "/select,\"" + zip + "\"" : "\"" + outDir + "\"") { UseShellExecute = true });
    }
}
