using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// Updates from the team folder, going back, and the skipped version (TeamProgramFile,
/// UpdateWaiting, CheckForUpdate, UpdateFrom, GoBackVersion, SkippedVersion in Watchlog.ahk).
/// Whoever looks after the tool puts the new "Watchlog Preview.exe" in the same folder as the
/// team templates (or in the folder you pick under Settings > Updates). It only ever updates
/// from that one folder, keeps the old exe as a backup, and never touches settings.
/// </summary>
internal static class Updater
{
    private const string ExeName = "Watchlog Preview.exe";
    private static string Me => Environment.ProcessPath ?? "";
    private static string Data => Hands.Data.Paths.Data;
    private static string LastUsed => Path.Combine(Data, "last used.ini");
    private static string? _offered;

    /// <summary>This build's preview number (the "14" of 4.0 preview 14).</summary>
    public static int Mine { get; } = PreviewOf(Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "");

    public static int PreviewOf(string version) => Regex.Match(version, @"preview\s*(\d+)", RegexOptions.IgnoreCase) is { Success: true } m ? int.Parse(m.Groups[1].Value) : 0;

    public static int FileVersion(string f)
    {
        try
        {
            return File.Exists(f) ? PreviewOf(FileVersionInfo.GetVersionInfo(f).ProductVersion ?? "") : 0;
        }
        catch (IOException)
        {
            return 0;
        }
    }

    /// <summary>The team folder's exe, or "" (no folder, or it is this very file).</summary>
    public static string TeamFile()
    {
        var dir = Hands.Data.Cfg("Updates", "Folder", "").Trim();
        if (dir == "")
        {
            var shared = Hands.Data.Cfg("Templates", "Shared", "").Trim(' ', '\t', '"');
            if (shared == "")
                return "";
            dir = Path.GetDirectoryName(shared) ?? "";
        }
        var f = Path.Combine(dir, ExeName);
        return string.Equals(f, Me, StringComparison.OrdinalIgnoreCase) ? "" : f;
    }

    public static int Skipped => int.TryParse(WinIniStore.Instance.Read(LastUsed, "Updates", "SkipPreview", "").Trim(), out var n) ? n : 0;

    public static bool Waiting(out int theirs)
    {
        theirs = FileVersion(TeamFile());
        return theirs > Mine && theirs != Skipped;
    }

    /// <summary>On start (a few seconds in): offers a newer exe from the team folder, once per run.</summary>
    public static void CheckOnStart(bool manual = false)
    {
        if (!Waiting(out var v))
        {
            if (manual)
                Toast.Box(TeamFile() == "" ? "There's no team folder (no team templates file is picked), so updates are only offered from a folder of your own.\n\nSet one under Settings > Updates." : "This PC is up to date (4.0 preview " + Mine + ").", "Watchlog update");
            return;
        }
        if (_offered == v.ToString() && !manual)
            return;
        _offered = v.ToString();
        if (MessageBox.Show($"Watchlog preview {v} is in the team folder. This PC has preview {Mine}.\n\nUpdate now? It takes a few seconds. The old version is kept as a backup.",
                "Watchlog update", MessageBoxButton.YesNo, MessageBoxImage.Information) != MessageBoxResult.Yes)
        {
            Hands.Activity($"Update to preview {v} offered, Later chosen (new app)");
            return;
        }
        UpdateFrom(TeamFile(), v);
    }

    private static string BackupFor(int n) => Path.Combine(Data, "Watchlog Preview " + n + " (backup).exe");

    private static void UpdateFrom(string f, int v)
    {
        var backup = BackupFor(Mine);
        try
        {
            Directory.CreateDirectory(Data);
            // a running exe can be renamed but not overwritten: move it aside, put the new one in its place
            if (File.Exists(backup))
                File.Delete(backup);
            File.Move(Me, backup);
            try
            {
                File.Copy(f, Me, true);
            }
            catch
            {
                File.Move(backup, Me, true);
                throw;
            }
            Startup.ClearDownloadMark(Me);
        }
        catch (Exception ex)
        {
            Hands.Activity($"Update to preview {v} failed: {ex.Message} (new app)");
            MessageBox.Show($"Couldn't update: {ex.Message}\n\nThis PC stays on preview {Mine}.", "Watchlog update", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Hands.Activity($"Updated from preview {Mine} to {v} from {f} (old copy kept: {backup}) (new app)");
        Restart();
    }

    private static void Restart()
    {
        Process.Start(new ProcessStartInfo(Me) { UseShellExecute = true });
        Application.Current.Shutdown();
    }

    public static void GoBack()
    {
        string? best = null;
        int bestV = 0;
        if (Directory.Exists(Data))
            foreach (var f in Directory.GetFiles(Data, "Watchlog Preview * (backup).exe"))
            {
                var m = Regex.Match(Path.GetFileName(f), @"^Watchlog Preview (\d+) \(backup\)");
                if (m.Success && int.Parse(m.Groups[1].Value) is var n && n < Mine && n > bestV)
                {
                    best = f;
                    bestV = n;
                }
            }
        if (best is null)
        {
            Toast.Box("There is no earlier version kept on this PC. Watchlog keeps the old one each time it updates.", "Watchlog");
            return;
        }
        if (MessageBox.Show($"Go back from preview {Mine} to preview {bestV}?\n\nWatchlog restarts on the older version, and preview {Mine} won't be offered again until you choose 'Offer the skipped update again' (tray > Advanced).",
                "Watchlog", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;
        var keep = BackupFor(Mine);
        try
        {
            WinIniStore.Instance.Write(LastUsed, "Updates", "SkipPreview", Mine.ToString());
            if (File.Exists(keep))
                File.Delete(keep);
            File.Move(Me, keep);
            try
            {
                File.Copy(best, Me, true);
            }
            catch
            {
                File.Move(keep, Me, true);
                throw;
            }
            Startup.ClearDownloadMark(Me);
        }
        catch (Exception ex)
        {
            WinIniStore.Instance.DeleteKey(LastUsed, "Updates", "SkipPreview");
            Hands.Activity($"Going back to preview {bestV} failed: {ex.Message} (new app)");
            MessageBox.Show("Couldn't go back: " + ex.Message, "Watchlog", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Hands.Activity($"Went back from preview {Mine} to {bestV} (new app)");
        Restart();
    }

    public static void ClearSkipped()
    {
        WinIniStore.Instance.DeleteKey(LastUsed, "Updates", "SkipPreview");
        Toast.Show("The newer version will be offered again.", 2500);
    }
}
