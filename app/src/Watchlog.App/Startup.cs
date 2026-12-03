using System.IO;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// Start with Windows (StartupShortcuts, SetStartup, CheckStartWithWindows,
/// IsCloudPath, ClearDownloadMark in Watchlog.ahk). A shortcut in the Startup
/// folder opens the copy kept on this PC's own drive, never one in OneDrive or
/// a network folder (Windows asks "Do you want to run this file?" at every
/// sign-in for those).
/// </summary>
internal static class Startup
{
    private static string StartupDir => Environment.GetFolderPath(Environment.SpecialFolder.Startup);
    private static string ShortcutPath => Path.Combine(StartupDir, "Watchlog.lnk");
    /// <summary>This PC's own copy, for starting with Windows when the exe is in OneDrive or a network folder
    /// (not Programs\Watchlog: that is where the old AutoHotkey Watchlog.exe installed itself).</summary>
    internal static string InstallDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Watchlog", "Program");
    internal static string InstallExe => Path.Combine(InstallDir, "Watchlog.exe");
    // the names used before 4.0.0 (the test builds)
    private static string OldShortcutPath => Path.Combine(StartupDir, "Watchlog Preview.lnk");
    private static string OldInstallDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Watchlog Preview");

    /// <summary>
    /// From the test builds to 4.0.0: a "Watchlog Preview" Startup shortcut becomes "Watchlog" (pointing at
    /// this exe), and the old installed copy is removed, so nothing starts twice or is left behind.
    /// Runs once at start; does nothing when there's nothing old.
    /// </summary>
    public static void MoveFromPreviewName()
    {
        try
        {
            if (File.Exists(OldShortcutPath))
            {
                File.Delete(OldShortcutPath);
                Set(true);
                Hands.Activity("Start with Windows moved from the Watchlog Preview shortcut to the Watchlog one");
            }
            if (Directory.Exists(OldInstallDir) && !Me.StartsWith(OldInstallDir + "\\", StringComparison.OrdinalIgnoreCase))
            {
                Directory.Delete(OldInstallDir, true);
                Hands.Activity("Removed the old installed copy in " + OldInstallDir);
            }
        }
        catch (Exception ex)
        {
            Hands.Activity("Moving from the Watchlog Preview name: " + ex.Message);
        }
    }

    /// <summary>True for a shortcut that starts the old AutoHotkey Watchlog (an .ahk, or an exe of version 3).</summary>
    private static bool IsOldWatchlog(string target)
    {
        if (target.EndsWith(".ahk", StringComparison.OrdinalIgnoreCase))
            return true;
        try
        {
            return File.Exists(target) && (System.Diagnostics.FileVersionInfo.GetVersionInfo(target).FileVersion ?? "").StartsWith("3.");
        }
        catch (Exception)
        {
            return false;
        }
    }
    internal static string Me => Environment.ProcessPath ?? "";

    /// <summary>True for a path in OneDrive or on a network share.</summary>
    public static bool IsCloudPath(string path)
    {
        if (path.StartsWith(@"\\", StringComparison.Ordinal))
            return true;
        foreach (var v in new[] { "OneDrive", "OneDriveCommercial", "OneDriveConsumer" })
        {
            var d = Environment.GetEnvironmentVariable(v);
            if (!string.IsNullOrEmpty(d) && path.StartsWith(d.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return path.Contains(@"\OneDrive", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Removes the "downloaded from the internet" mark Windows keeps beside a file.</summary>
    public static bool ClearDownloadMark(string path)
    {
        try
        {
            return File.Exists(path + ":Zone.Identifier") && DeleteFile(path + ":Zone.Identifier");
        }
        catch (Exception)
        {
            return false;
        }
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    private static extern bool DeleteFile(string path);

    /// <summary>What the Startup shortcut should open: the installed copy when there is one.</summary>
    private static string Target() => File.Exists(InstallExe) ? InstallExe : Me;

    /// <summary>On when the Startup folder's Watchlog shortcut opens this app (the old AutoHotkey Watchlog used the same name).</summary>
    public static bool IsOn()
    {
        if (!File.Exists(ShortcutPath))
            return false;
        try
        {
            return !IsOldWatchlog(ShortcutTarget());
        }
        catch (Exception)
        {
            return true;
        }
    }

    public static void Set(bool on)
    {
        if (!on)
        {
            if (IsOn())
                File.Delete(ShortcutPath);
            Hands.Activity("Start with Windows turned off");
            return;
        }
        // an exe in OneDrive or a network folder is copied to this PC's own drive first
        if (IsCloudPath(Me) && !File.Exists(InstallExe))
        {
            Directory.CreateDirectory(InstallDir);
            File.Copy(Me, InstallExe, true);
            ClearDownloadMark(InstallExe);
            Hands.Activity("Copied " + Me + " to " + InstallExe + " for starting with Windows");
        }
        MakeShortcut(Target());
        Hands.Activity("Start with Windows turned on (" + Target() + ")");
    }

    private static void MakeShortcut(string target) => MakeLink(ShortcutPath, target, "/startup", "Watchlog");

    /// <summary>Makes a shortcut file (the Startup one, the Start menu one).</summary>
    internal static void MakeLink(string lnkPath, string target, string args, string description)
    {
        var t = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("Windows can't make shortcuts here");
        dynamic sh = Activator.CreateInstance(t)!;
        dynamic lnk = sh.CreateShortcut(lnkPath);
        lnk.TargetPath = target;
        lnk.Arguments = args;
        lnk.WorkingDirectory = Path.GetDirectoryName(target) ?? "";
        lnk.Description = description;
        lnk.Save();
    }

    /// <summary>The Startup shortcut's target when there is one (changed when the exe moves to its installed place).</summary>
    internal static void Retarget(string target)
    {
        if (IsOn())
            MakeShortcut(target);
    }

    internal static string ShortcutTarget()
    {
        var t = Type.GetTypeFromProgID("WScript.Shell");
        if (t is null)
            return "";
        dynamic sh = Activator.CreateInstance(t)!;
        dynamic lnk = sh.CreateShortcut(ShortcutPath);
        return (string)lnk.TargetPath;
    }

    /// <summary>Tray > Advanced > Check start with Windows: what is set, and fixes it when it points somewhere wrong.</summary>
    public static void Check()
    {
        var r = "Watchlog is running from:\n" + Me + (IsCloudPath(Me) ? "\n  (OneDrive or a network folder: Windows will ask before running it)" : "") + "\n\n";
        r += "Installed copy on this PC: " + (File.Exists(InstallExe) ? InstallExe : "none") + "\n\n";
        bool bad = false;
        if (!IsOn())
            r += "Start with Windows: off (no shortcut in the Startup folder).\n";
        else
        {
            var target = ShortcutTarget();
            r += "Startup shortcut opens:\n" + target + "\n";
            if (IsCloudPath(target))
            {
                r += "  PROBLEM: that's in OneDrive or a network folder, so Windows asks before running it at every sign-in.\n";
                bad = true;
            }
            else if (!File.Exists(target))
            {
                r += "  PROBLEM: that file isn't there.\n";
                bad = true;
            }
            else
                r += "  OK.\n";
        }
        var marked = File.Exists(Me + ":Zone.Identifier");
        r += "\nDownloaded-file mark on the exe: " + (marked ? "yes (cleared when the app starts)" : "none") + "\n";
        Hands.Activity("Checked start with Windows: " + (!IsOn() ? "off" : bad ? "problem" : "ok"));
        if (!bad)
        {
            Toast.Box(r, "Watchlog: start with Windows");
            return;
        }
        var ans = Msg.Show(r + "\nFix it? The shortcut will open " + Target() + ".", "Watchlog: start with Windows",
            System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning);
        if (ans == System.Windows.MessageBoxResult.Yes)
        {
            Set(true);
            Toast.Show("Startup shortcut fixed", 2000);
        }
    }
}
