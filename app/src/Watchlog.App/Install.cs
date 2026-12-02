using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// Installing Watchlog on this PC (InstallSelf and Uninstall in Watchlog.ahk): no administrator rights, nothing
/// outside your own profile. The exe is copied to %LOCALAPPDATA%\Watchlog\Program, a Start menu entry and an
/// entry in Settings > Apps are added, and Start with Windows points at the installed copy. Passwords, settings
/// and templates stay where they are. Uninstall (Settings > Apps, or tray > Advanced) takes all of that away again.
/// </summary>
internal static class Install
{
    private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Watchlog 4";
    private static string StartMenuLink => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Watchlog.lnk");
    private static string Marks => Path.Combine(Hands.Data.Paths.Data, "last used.ini");

    /// <summary>True when this exe is the installed copy.</summary>
    public static bool IsInstalledCopy =>
        string.Equals(Startup.Me, Startup.InstallExe, StringComparison.OrdinalIgnoreCase);

    public static bool Installed => File.Exists(Startup.InstallExe);

    /// <summary>
    /// Shortly after start: offers to install (once), or to update an installed copy that is older than this one (once per version).
    /// Returns true when it handed over to the installed copy (this one is closing).
    /// </summary>
    public static bool OfferOnStart()
    {
        if (IsInstalledCopy || Startup.Me == "")
            return false;
        var ini = WinIniStore.Instance;
        if (!Installed)
        {
            if (ini.Read(Marks, "Install", "Offered", "") == "1")
                return false;
            ini.Write(Marks, "Install", "Offered", "1");
            if (Msg.Show("Install Watchlog on this PC?\n\nIt makes a copy of Watchlog on this PC's own drive, adds Watchlog to the Start menu and to Settings > Apps (so it can be removed there), and can start with Windows.\n\nNo administrator rights are needed. Your settings, templates and passwords stay where they are.",
                    "Install Watchlog", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return false;
            return Run(askStartup: true);
        }
        // an installed copy exists: is this one newer?
        var mine = Updater.Mine;
        var theirs = Updater.FileVersion(Startup.InstallExe);
        if (theirs >= mine || ini.Read(Marks, "Install", "UpdateOffered", "") == mine.ToString())
            return false;
        ini.Write(Marks, "Install", "UpdateOffered", mine.ToString());
        if (Msg.Show("This is Watchlog " + Updater.Text + ". The copy installed on this PC is older (" + Updater.Display(theirs) + ").\n\nUpdate the installed copy to this one and open it?",
                "Watchlog", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return false;
        return Run(askStartup: false);
    }

    /// <summary>Installs from this exe and opens the installed copy. True when it did (this copy is closing).</summary>
    public static bool Run(bool askStartup)
    {
        var me = Startup.Me;
        try
        {
            Directory.CreateDirectory(Startup.InstallDir);
            Backups.Safety("before installing");
            File.Copy(me, Startup.InstallExe, true);
            Startup.ClearDownloadMark(Startup.InstallExe);
            Startup.MakeLink(StartMenuLink, Startup.InstallExe, "", "Watchlog");
            using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                k.SetValue("DisplayName", "Watchlog");
                k.SetValue("DisplayVersion", Updater.Text);
                k.SetValue("DisplayIcon", Startup.InstallExe);
                k.SetValue("InstallLocation", Startup.InstallDir);
                k.SetValue("Publisher", "Jakob Blair Vanness");
                k.SetValue("UninstallString", "\"" + Startup.InstallExe + "\" /uninstall");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("EstimatedSize", (int)(new FileInfo(Startup.InstallExe).Length / 1024), RegistryValueKind.DWord);
            }
            var startup = Startup.IsOn();
            if (askStartup && !startup && Msg.Show("Start Watchlog when you sign in to Windows?", "Install Watchlog", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                Startup.Set(true);
            else
                Startup.Retarget(Startup.InstallExe);
            Hands.Activity("Installed Watchlog " + Updater.Text + " to " + Startup.InstallDir + " (Start menu and Apps list entries added)");
        }
        catch (Exception ex)
        {
            Hands.Activity("Install failed: " + ex.Message);
            Msg.Show("Couldn't install Watchlog:\n\n" + ex.Message + "\n\nIt keeps running from where it is.", "Install Watchlog", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        Process.Start(new ProcessStartInfo(Startup.InstallExe, "/restart") { UseShellExecute = true });
        MainWindow.ExitApp();
        return true;
    }

    /// <summary>Takes the Start menu entry, the Apps list entry, the Startup shortcut and the installed copy away. Settings, templates and passwords stay (passwords only go when you say so).</summary>
    public static void Uninstall()
    {
        if (Msg.Show("Remove Watchlog from this PC?\n\nYour settings, templates and shift journal stay in:\n" + Hands.Data.Paths.Home,
                "Watchlog uninstall", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;
        bool passwords = Msg.Show("Also delete the passwords Watchlog saved on this PC (in Windows Credential Manager)?\n\nYes = delete them\nNo = keep them, in case you install Watchlog again",
            "Watchlog uninstall", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
        if (passwords)
            foreach (var l in Logins.All())
                try { Logins.Remove(l.User); } catch (Exception) { }
        FirstRun.CloseOtherCopies();
        try
        {
            if (Startup.IsOn() && string.Equals(Startup.ShortcutTarget(), Startup.InstallExe, StringComparison.OrdinalIgnoreCase))
                Startup.Set(false);
            if (File.Exists(StartMenuLink))
                File.Delete(StartMenuLink);
            Registry.CurrentUser.DeleteSubKey(UninstallKey, false);
        }
        catch (Exception) { }
        Hands.Activity("Watchlog uninstalled from " + Startup.InstallDir);
        Msg.Show("Watchlog has been removed from this PC.", "Watchlog uninstall", MessageBoxButton.OK, MessageBoxImage.Information);
        // a running exe can't be deleted: let it finish, then remove the folder from a separate command
        if (Directory.Exists(Startup.InstallDir))
            Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"" + Startup.InstallDir + "\"")
            { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
    }
}
