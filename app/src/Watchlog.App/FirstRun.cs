using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// What a new operator's first start needs (InstallBuiltIns in Watchlog.ahk), and the move
/// away from AutoHotkey: the Watchlog folder is made, templates.txt is put in it when it's
/// missing (the one beside the exe from a copy to share, else the one built into the app),
/// typed code words are on from the start when there's no old Watchlog on this PC, and
/// files kept in Documents\AutoHotkey can be copied to Documents\Watchlog.
/// </summary>
internal static class FirstRun
{
    private static bool? _old;

    /// <summary>
    /// True when the AutoHotkey Watchlog is on this PC: its installed exe (version 3), or it running now
    /// (a hidden AutoHotkey window with Watchlog in its title). Only then do the "take over / give back"
    /// words and the parking of its keys make sense.
    /// </summary>
    public static bool OldWatchlog
    {
        get
        {
            if (_old is { } v)
                return v;
            bool found = false;
            try
            {
                var installed = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Watchlog", "Watchlog.exe");
                found = File.Exists(installed) && (FileVersionInfo.GetVersionInfo(installed).FileVersion ?? "").StartsWith("3.");
                for (IntPtr h = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "AutoHotkey", null); !found && h != IntPtr.Zero; h = FindWindowEx(IntPtr.Zero, h, "AutoHotkey", null))
                {
                    var t = new System.Text.StringBuilder(512);
                    GetWindowText(h, t, t.Capacity);
                    found = t.ToString().Contains("Watchlog", StringComparison.OrdinalIgnoreCase) || t.ToString().Contains("Log Templates", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (Exception) { }
            _old = found;
            return found;
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string? title);

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr h, System.Text.StringBuilder text, int max);

    /// <summary>
    /// Closes a Watchlog 4 test build ("Watchlog Preview.exe") or another copy of this app that is still running,
    /// so two never catch the same keys (CloseOtherCopies in Watchlog.ahk). The old AutoHotkey Watchlog is left alone.
    /// </summary>
    public static void CloseOtherCopies()
    {
        var me = Environment.ProcessId;
        foreach (var name in new[] { "Watchlog Preview", "WatchlogPreview", "Watchlog" })
        {
            Process[] list;
            try { list = Process.GetProcessesByName(name); }
            catch (Exception) { continue; }
            foreach (var p in list)
            {
                try
                {
                    if (p.Id == me)
                        continue;
                    var file = p.MainModule?.FileName ?? "";
                    if (file == "" || !(FileVersionInfo.GetVersionInfo(file).FileVersion ?? "").StartsWith("4."))
                        continue;       // the AutoHotkey Watchlog.exe is version 3
                    p.Kill();
                    p.WaitForExit(3000);
                }
                catch (Exception) { }
            }
        }
    }

    /// <summary>The folder the exe was started from ("" when unknown).</summary>
    private static string ExeDir => Path.GetDirectoryName(Environment.ProcessPath ?? "") ?? "";

    /// <summary>Makes the Watchlog folders and puts templates.txt in place when it's missing. Never overwrites.</summary>
    public static void PutStarterFiles(WatchlogPaths paths)
    {
        try
        {
            Directory.CreateDirectory(paths.Home);
            Directory.CreateDirectory(paths.Data);
            if (File.Exists(paths.Templates))
                return;
            var lastGood = Path.Combine(paths.Data, "templates (last good copy).txt");
            var beside = ExeDir == "" ? "" : Path.Combine(ExeDir, "templates.txt");
            if (File.Exists(lastGood))
            {
                File.Copy(lastGood, paths.Templates, false);
                Log("templates.txt was missing: put back the last good copy", paths);
            }
            else if (beside != "" && File.Exists(beside) && !SameFile(beside, paths.Templates))
            {
                File.Copy(beside, paths.Templates, false);
                Log("Put templates.txt in " + paths.Home + " (from the copy beside the app)", paths);
            }
            else if (WriteBuiltIn("templates.txt", paths.Templates, overwrite: false))
                Log("Put the built-in templates.txt in " + paths.Home, paths);
        }
        catch (Exception ex)
        {
            Log("Couldn't put the starter files in " + paths.Home + ": " + ex.Message, paths);
        }
    }

    /// <summary>A new operator with no old Watchlog gets typed code words on from the start (once; the button still turns them off).</summary>
    public static void DefaultCodeWords()
    {
        var own = KeyHook.OwnFile;
        if (WinIniStore.Instance.Read(own, "Triggers", "TakeOver", "\u0001") != "\u0001" || OldWatchlog)
            return;
        WinIniStore.Instance.Write(own, "Triggers", "TakeOver", "yes");
        Hands.Activity("New on this PC with no old Watchlog: typed code words on from the start");
    }

    /// <summary>Writes a file built into the app (templates.txt, READ ME, LICENCE). False when it isn't built in or couldn't be written.</summary>
    public static bool WriteBuiltIn(string name, string to, bool overwrite)
    {
        if (!overwrite && File.Exists(to))
            return false;
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (s is null)
            return false;
        using var f = File.Create(to);
        s.CopyTo(f);
        return true;
    }

    private static bool SameFile(string a, string b) =>
        string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);

    private static void Log(string what, WatchlogPaths paths)
    {
        try
        {
            File.AppendAllText(Path.Combine(paths.Data, "activity.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + what + "\r\n");
        }
        catch (Exception) { }
    }

    // ---- Leaving the AutoHotkey folder

    /// <summary>The files Watchlog keeps in its folder (the same ones the backups take, plus incidents and the guides).</summary>
    private static readonly string[] HomeFiles =
    {
        "settings.ini", "templates.txt", "my-templates.txt", "autocorrect.txt", "picker pins.txt", "remembered.ini",
        "incidents.txt", "team-settings.ini", "LICENCE.txt",
    };

    /// <summary>True when Watchlog's files are being read from Documents\AutoHotkey.</summary>
    public static bool InAutoHotkeyFolder(WatchlogPaths p) =>
        Path.GetFileName(p.Home.TrimEnd('\\')).Equals("AutoHotkey", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Copies Watchlog's files from Documents\AutoHotkey to Documents\Watchlog, so AutoHotkey and its
    /// folder can be deleted. Nothing is deleted or moved: the AutoHotkey folder stays as it is.
    /// </summary>
    public static void LeaveAutoHotkeyFolder(bool askFirst = true)
    {
        var p = Hands.Data.Paths;
        const string T = "Move off the AutoHotkey folder";
        if (!InAutoHotkeyFolder(p))
        {
            if (!askFirst)
                Toast.Box("Watchlog's files are already in:\n" + p.Home + "\n\nNothing in the AutoHotkey folder is used.", T);
            return;
        }
        var to = Path.Combine(p.Documents, "Watchlog");
        if (Msg.Show("Your Watchlog settings and templates are still read from the AutoHotkey folder:\n" + p.Home
                + "\n\nCopy them to " + to + " and use them from there? Then AutoHotkey and its folder aren't needed by Watchlog any more."
                + "\n\nNothing is deleted: the AutoHotkey folder stays as it is until you delete it yourself.",
                T, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        string copied = "", skipped = "", failed = "";
        Backups.Safety("before moving off the AutoHotkey folder");
        try
        {
            Directory.CreateDirectory(to);
        }
        catch (Exception ex)
        {
            Toast.Box("Couldn't make the folder:\n" + to + "\n\n" + ex.Message, T);
            return;
        }
        foreach (var n in HomeFiles)
        {
            var from = Path.Combine(p.Home, n);
            if (!File.Exists(from))
                continue;
            var dest = Path.Combine(to, n);
            // a file already there is kept (it may be newer), except settings.ini: its being there is what switches folders
            if (File.Exists(dest) && n != "settings.ini")
            {
                skipped += "   " + n + "\n";
                continue;
            }
            try
            {
                File.Copy(from, dest, true);
                copied += "   " + n + "\n";
            }
            catch (Exception ex)
            {
                failed += "   " + n + "  (" + ex.Message + ")\n";
            }
        }
        if (!File.Exists(Path.Combine(to, "settings.ini")))
        {
            Toast.Box("settings.ini couldn't be copied, so Watchlog keeps using the AutoHotkey folder.\n\n" + failed, T);
            return;
        }
        Hands.Data = AppData.Load();
        if (KeyHook.On)
            KeyHook.Reload();
        Hands.Activity("Copied Watchlog's files from " + p.Home + " to " + to + ": " + copied.Replace("\n   ", ", ").Trim(' ', '\n'));
        Msg.Show("Done. Watchlog now uses:\n" + to + "\n\nCopied:\n" + copied
            + (skipped != "" ? "\nAlready there, so kept as they were:\n" + skipped : "")
            + (failed != "" ? "\nNot copied:\n" + failed : "")
            + "\nThe AutoHotkey folder wasn't touched. Once a shift has gone fine, you can delete it (and uninstall AutoHotkey).", "Watchlog - " + T, MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
