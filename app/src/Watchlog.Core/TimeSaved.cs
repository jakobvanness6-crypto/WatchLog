using System.Globalization;

namespace Watchlog.Core;

/// <summary>
/// One line of time saved.ini: "logs,logins,stamps,keystrokes,clicks,autocorrect words".
/// Older lines have fewer numbers; the missing ones count as 0 (same as Watchlog).
/// </summary>
public readonly record struct Counts(long Logs, long Logins, long Stamps, long Keys, long Clicks, long AutoWords)
{
    public static Counts Parse(string? line)
    {
        var p = (line ?? "").Split(',');
        long N(int i) => i < p.Length && long.TryParse(p[i].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;
        return new Counts(N(0), N(1), N(2), N(3), N(4), N(5));
    }

    public static Counts operator +(Counts a, Counts b) =>
        new(a.Logs + b.Logs, a.Logins + b.Logins, a.Stamps + b.Stamps, a.Keys + b.Keys, a.Clicks + b.Clicks, a.AutoWords + b.AutoWords);
}

/// <summary>One item of the shift count: "times,keystrokes,clicks".</summary>
public sealed record ItemCount(string Name, long Times, long Keys, long Clicks)
{
    public static ItemCount Parse(string name, string? line)
    {
        var p = (line ?? "").Split(',');
        long N(int i) => i < p.Length && long.TryParse(p[i].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;
        return new ItemCount(name, N(0), N(1), N(2));
    }

    public ItemKind Kind => Items.KindOf(Name);
}

/// <summary>How long one kind of log took this shift: times, total ms, slowest ms.</summary>
public readonly record struct LogTiming(long Times, long TotalMs, long SlowestMs)
{
    public double AverageSeconds => Times > 0 ? TotalMs / 1000.0 / Times : 0;
}

public enum ItemKind { Log, Alert, Other }

public static class Items
{
    /// <summary>Same rule as Watchlog's ItemKind(): logins, stamps, app switches,
    /// new daily logs and autocorrect aren't logs; Alert Grid clears are their own kind.</summary>
    public static ItemKind KindOf(string name)
    {
        if (name == "Alert Grid clear")
            return ItemKind.Alert;
        foreach (var start in new[] { "Login ", "Stamp ", "Switch to ", "iTrak new ", "Autocorrect: " })
        {
            if (name.StartsWith(start, StringComparison.Ordinal))
                return ItemKind.Other;
        }
        return ItemKind.Log;
    }
}

/// <summary>
/// Everything in %LOCALAPPDATA%\Watchlog\time saved.ini, the way the
/// AutoHotkey Watchlog writes it (see CountSaved in Watchlog.ahk).
/// </summary>
public sealed class TimeSavedData
{
    public SortedDictionary<DateOnly, Counts> Days { get; } = new();
    public List<(DateOnly Day, ItemCount Item)> DayItems { get; } = new();
    public Counts ShiftCounts { get; private set; }
    public DateTime? ShiftStart { get; private set; }
    public DateTime? ShiftLast { get; private set; }
    public bool ShiftEnded { get; private set; }
    public List<ItemCount> ShiftItems { get; } = new();
    public Dictionary<string, LogTiming> ShiftTimes { get; } = new(StringComparer.OrdinalIgnoreCase);
    public DateOnly? First { get; private set; }

    public static TimeSavedData Load(string path) => FromIni(IniFile.Load(path));

    public static TimeSavedData FromIni(IniFile ini)
    {
        var d = new TimeSavedData();
        foreach (var kv in ini.Section("Days"))
        {
            if (TryDay(kv.Key, out var day))
                d.Days[day] = d.Days.TryGetValue(day, out var had) ? had + Counts.Parse(kv.Value) : Counts.Parse(kv.Value);
        }
        foreach (var kv in ini.Section("DayItems"))
        {
            int bar = kv.Key.IndexOf('|');
            if (bar > 0 && TryDay(kv.Key[..bar], out var day))
                d.DayItems.Add((day, ItemCount.Parse(kv.Key[(bar + 1)..], kv.Value)));
        }
        foreach (var kv in ini.Section("ShiftItems"))
            d.ShiftItems.Add(ItemCount.Parse(kv.Key, kv.Value));
        foreach (var kv in ini.Section("ShiftTimes"))
        {
            var it = ItemCount.Parse(kv.Key, kv.Value);
            d.ShiftTimes[kv.Key] = new LogTiming(it.Times, it.Keys, it.Clicks);
        }
        d.ShiftCounts = Counts.Parse(ini.Get("Shift", "Counts"));
        d.ShiftStart = TryStamp(ini.Get("Shift", "Start"));
        d.ShiftLast = TryStamp(ini.Get("Shift", "Last"));
        var ended = ini.Get("Shift", "Ended", "0").Trim();
        d.ShiftEnded = ended != "" && ended != "0";
        if (TryDay(ini.Get("Info", "First"), out var first))
            d.First = first;
        else if (d.Days.Count > 0)
            d.First = d.Days.Keys.First();
        return d;
    }

    /// <summary>A shift is going when something was counted in the last 6 hours
    /// and End of shift hasn't been pressed since (same rule as Watchlog).</summary>
    public bool ShiftActive(DateTime now) =>
        ShiftLast is { } last && !ShiftEnded && (now - last).TotalHours < 6;

    public Counts CurrentShift(DateTime now) => ShiftActive(now) ? ShiftCounts : default;

    public IReadOnlyList<ItemCount> CurrentShiftItems(DateTime now) =>
        ShiftActive(now) ? ShiftItems.OrderByDescending(i => i.Times).ThenBy(i => i.Name).ToList() : Array.Empty<ItemCount>();

    /// <summary>Adds up the days from <paramref name="from"/> to <paramref name="to"/> (both included).</summary>
    public Counts Total(DateOnly? from = null, DateOnly? to = null)
    {
        var t = default(Counts);
        foreach (var (day, c) in Days)
        {
            if ((from is null || day >= from) && (to is null || day <= to))
                t += c;
        }
        return t;
    }

    /// <summary>The items done between two days, added up by name, most done first.</summary>
    public IReadOnlyList<ItemCount> ItemsBetween(DateOnly from, DateOnly to) =>
        DayItems.Where(x => x.Day >= from && x.Day <= to)
            .GroupBy(x => x.Item.Name, StringComparer.OrdinalIgnoreCase)
            .Select(g => new ItemCount(g.First().Item.Name, g.Sum(x => x.Item.Times), g.Sum(x => x.Item.Keys), g.Sum(x => x.Item.Clicks)))
            .OrderByDescending(i => i.Times).ThenBy(i => i.Name)
            .ToList();

    private static bool TryDay(string s, out DateOnly day) =>
        DateOnly.TryParseExact(s.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);

    private static DateTime? TryStamp(string s) =>
        DateTime.TryParseExact(s.Trim(), "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : null;
}

/// <summary>Turns keystrokes and clicks into time, the same way Watchlog does.</summary>
public static class TimeMath
{
    /// <summary>40 words a minute.</summary>
    public const double KeysPerMinute = 200;

    public static double Minutes(long keys, long clicks, double secondsPerClick) =>
        keys / KeysPerMinute + clicks * secondsPerClick / 60.0;

    public static double Minutes(Counts c, double secondsPerClick) => Minutes(c.Keys, c.Clicks, secondsPerClick);

    /// <summary>"under a minute" / "about 12 minutes" / "about 3.5 hours" (Watchlog's SavedTime).</summary>
    public static string Describe(double minutes)
    {
        if (minutes < 1)
            return "under a minute";
        if (minutes < 60)
        {
            var m = (long)Math.Round(minutes, MidpointRounding.AwayFromZero);
            return $"about {m} minute{(m == 1 ? "" : "s")}";
        }
        var h = Math.Round(minutes / 60, 1, MidpointRounding.AwayFromZero);
        return $"about {h.ToString("0.0", CultureInfo.InvariantCulture)} hours";
    }

    /// <summary>Short form for tiles: "0 min", "42 min", "3.5 h".</summary>
    public static string Short(double minutes)
    {
        if (minutes < 60)
            return $"{Math.Round(minutes, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture)} min";
        return $"{(minutes / 60).ToString("0.0", CultureInfo.InvariantCulture)} h";
    }

    public static string Commas(long n) => n.ToString("#,0", CultureInfo.InvariantCulture);

    /// <summary>[TimeSaved] SecondsPerClick= (default 0.5, allowed 0 to 10), own settings first, then team.</summary>
    public static double SecondsPerClick(IniFile settings, IniFile team)
    {
        var raw = settings.Get("TimeSaved", "SecondsPerClick", "");
        if (raw == "")
            raw = team.Get("TimeSaved", "SecondsPerClick", "0.5");
        return double.TryParse(raw.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v >= 0 && v <= 10 ? v : 0.5;
    }
}
