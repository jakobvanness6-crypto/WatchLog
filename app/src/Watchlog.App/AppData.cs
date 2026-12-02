using System.IO;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// One fresh read of everything the preview shows. Taken again on every
/// refresh, so the numbers follow what the AutoHotkey Watchlog writes.
/// </summary>
public sealed class AppData
{
    public required WatchlogPaths Paths { get; init; }
    public required IniFile Settings { get; init; }
    public required IniFile TeamSettings { get; init; }
    public required TimeSavedData Saved { get; init; }
    public required double SecondsPerClick { get; init; }
    public required DateTime Now { get; init; }

    public DateOnly Today => DateOnly.FromDateTime(Now);

    public bool FoundWatchlog => File.Exists(Paths.Settings) || File.Exists(Paths.TimeSaved);

    public double Minutes(Counts c) => TimeMath.Minutes(c, SecondsPerClick);
    public double Minutes(ItemCount i) => TimeMath.Minutes(i.Keys, i.Clicks, SecondsPerClick);

    /// <summary>A setting the way Watchlog reads it: own settings.ini, then team-settings.ini, then the default.</summary>
    public string Cfg(string section, string key, string fallback)
    {
        var own = Settings.Get(section, key, "\u0001");
        if (own != "\u0001")
            return own;
        var team = TeamSettings.Get(section, key, "\u0001");
        return team != "\u0001" ? team : fallback;
    }

    public bool DarkLook
    {
        get
        {
            // never chosen on this PC: follow Windows' own light / dark setting
            var v = Cfg("Look", "Dark", "auto").Trim().ToLowerInvariant();
            if (v == "auto")
                return WindowsIsDark();
            return v is not ("no" or "off" or "0" or "false" or "");
        }
    }

    private static bool WindowsIsDark()
    {
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("AppsUseLightTheme") is int light && light == 0;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static AppData Load()
    {
        var paths = WatchlogPaths.Detect();
        var settings = IniFile.Load(paths.Settings);
        var teamPath = paths.TeamSettings(settings);
        var team = teamPath == "" ? new IniFile() : IniFile.Load(teamPath);
        return new AppData
        {
            Paths = paths,
            Settings = settings,
            TeamSettings = team,
            Saved = TimeSavedData.Load(paths.TimeSaved),
            SecondsPerClick = TimeMath.SecondsPerClick(settings, team),
            Now = DateTime.Now,
        };
    }
}
