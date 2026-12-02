namespace Watchlog.Core;

/// <summary>
/// Where the AutoHotkey Watchlog keeps its files, so the new app reads the
/// very same ones (nothing is copied or moved).
/// </summary>
public sealed class WatchlogPaths
{
    /// <summary>Documents\Watchlog for the exe (or the script's own folder).</summary>
    public required string Home { get; init; }

    /// <summary>%LOCALAPPDATA%\Watchlog: this PC only.</summary>
    public required string Data { get; init; }

    public required string Documents { get; init; }

    public string Settings => Path.Combine(Home, "settings.ini");
    public string TimeSaved => Path.Combine(Data, "time saved.ini");
    public string Templates => Path.Combine(Home, "templates.txt");

    public IReadOnlyList<string> JournalFolders =>
        new[] { Path.Combine(Documents, "Shift Journal"), Path.Combine(Data, "Shift Journal (this PC)") };

    /// <summary>team-settings.ini beside the team templates file ([Templates] Shared=), or "".</summary>
    public string TeamSettings(IniFile settings)
    {
        var shared = settings.Get("Templates", "Shared", "").Trim(' ', '\t', '"');
        if (shared == "")
            return "";
        var dir = Path.GetDirectoryName(shared);
        return string.IsNullOrEmpty(dir) ? "" : Path.Combine(dir, "team-settings.ini");
    }

    public static WatchlogPaths Detect()
    {
        var docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Watchlog");
        var home = Path.Combine(docs, "Watchlog");
        foreach (var candidate in new[] { Path.Combine(docs, "Watchlog"), Path.Combine(docs, "AutoHotkey") })
        {
            if (File.Exists(Path.Combine(candidate, "settings.ini")))
            {
                home = candidate;
                break;
            }
        }
        return new WatchlogPaths { Home = home, Data = data, Documents = docs };
    }
}
