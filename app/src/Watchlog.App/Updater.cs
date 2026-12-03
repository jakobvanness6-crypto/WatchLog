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
/// Whoever looks after the tool puts the new "Watchlog.exe" in the same folder as the
/// team templates (or in the folder you pick under Settings > Updates). It only ever updates
/// from that one folder, keeps the old exe as a backup, and never touches settings.
/// Versions are numbered 4.0.0, 4.0.1 ... (the test builds before 4.0.0 were "4.0 preview N";
/// those count as older than any 4.0.x).
/// </summary>
internal static class Updater
{
    private const string ExeName = "Watchlog.exe";
    private static string Me => Environment.ProcessPath ?? "";
    private static string Data => Hands.Data.Paths.Data;
    private static string LastUsed => Path.Combine(Data, "last used.ini");
    private static string? _offered;

    /// <summary>This build's version as it is shown, like 4.0.0.</summary>
    public static string Text { get; } = Clean(Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "");

    /// <summary>This build's version as a number to compare (4.0.0 = 40000; the old 4.0 preview 22 = 22).</summary>
    public static int Mine { get; } = Number(Text);

    private static string Clean(string v) => v.Split('+')[0].Trim();

    /// <summary>"4.0.1" = 40001, "4.0 preview 22" (or a bare "22") = 22, anything else = 0.</summary>
    public static int Number(string version)
    {
        if (Regex.Match(version, @"preview\s*(\d+)", RegexOptions.IgnoreCase) is { Success: true } p)
            return int.Parse(p.Groups[1].Value);
        if (Regex.Match(version.Trim(), @"^(\d+)\.(\d+)\.(\d+)") is { Success: true } m)
            return int.Parse(m.Groups[1].Value) * 10000 + int.Parse(m.Groups[2].Value) * 100 + int.Parse(m.Groups[3].Value);
        return int.TryParse(version.Trim(), out var n) ? n : 0;
    }

    /// <summary>A version number the way people read it: 4.0.1, or 4.0 preview 22 for the old test builds.</summary>
    public static string Display(int n) => n >= 10000 ? $"{n / 10000}.{n / 100 % 100}.{n % 100}" : "4.0 preview " + n;

    public static int FileVersion(string f)
    {
        try
        {
            return File.Exists(f) ? Number(FileVersionInfo.GetVersionInfo(f).ProductVersion ?? "") : 0;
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
                Toast.Box(TeamFile() == "" ? "There's no team folder (no team templates file is picked), so updates are only offered from a folder of your own.\n\nSet one under Settings > Updates." : "This PC is up to date (Watchlog " + Text + ").", "Watchlog update");
            return;
        }
        if (_offered == v.ToString() && !manual)
            return;
        _offered = v.ToString();
        if (Msg.Show($"Watchlog {Display(v)} is in the team folder. This PC has {Text}.\n\nUpdate now? It takes a few seconds. The old version is kept as a backup.",
                "Watchlog update", MessageBoxButton.YesNo, MessageBoxImage.Information) != MessageBoxResult.Yes)
        {
            Hands.Activity($"Update to {Display(v)} offered, Later chosen");
            return;
        }
        UpdateFrom(TeamFile(), v);
    }

    private static string BackupFor(int n) => Path.Combine(Data, "Watchlog " + Display(n) + " (backup).exe");

    private static void UpdateFrom(string f, int v)
    {
        var backup = BackupFor(Mine);
        Backups.Safety("before an update");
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
            Hands.Activity($"Update to {Display(v)} failed: {ex.Message}");
            Msg.Show($"Couldn't update: {ex.Message}\n\nThis PC stays on {Text}.", "Watchlog update", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Hands.Activity($"Updated from {Text} to {Display(v)} from {f} (old copy kept: {backup})");
        Restart();
    }

    public static void Restart()
    {
        Process.Start(new ProcessStartInfo(Me, "/restart") { UseShellExecute = true });
        MainWindow.ExitApp();
    }

    public static void GoBack()
    {
        string? best = null;
        int bestV = 0;
        if (Directory.Exists(Data))
            foreach (var f in Directory.GetFiles(Data, "Watchlog * (backup).exe"))
            {
                // "Watchlog 4.0.1 (backup).exe", "Watchlog 4.0 preview 22 (backup).exe", or the older "Watchlog Preview 22 (backup).exe"
                var m = Regex.Match(Path.GetFileName(f), @"^Watchlog (?:Preview )?(.+?) \(backup\)");
                if (m.Success && Number(m.Groups[1].Value) is var n && n > 0 && n < Mine && n > bestV)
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
        if (Msg.Show($"Go back from {Text} to {Display(bestV)}?\n\nWatchlog restarts on the older version, and {Text} won't be offered again until you choose 'Offer the skipped update again' (tray > Advanced).",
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
            Hands.Activity($"Going back to {Display(bestV)} failed: {ex.Message}");
            Msg.Show("Couldn't go back: " + ex.Message, "Watchlog", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Hands.Activity($"Went back from {Text} to {Display(bestV)}");
        Restart();
    }

    public static void ClearSkipped()
    {
        WinIniStore.Instance.DeleteKey(LastUsed, "Updates", "SkipPreview");
        Toast.Show("The newer version will be offered again.", 2500);
    }
}
