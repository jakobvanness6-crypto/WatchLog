using System.IO;
using System.Text.RegularExpressions;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// Break time tracker (Watchlog v3.29.0): a full-entry log named Break starts
/// the clock and closing its Daily Log Entry window ends it. Kept in
/// last used.ini [Break] (Since, Used, OpenSince, Win), shared with Watchlog.
/// </summary>
internal static class Break
{
    private static WinIniStore Ini => WinIniStore.Instance;
    private static string File => Path.Combine(Hands.Data.Paths.Data, "last used.ini");
    private static System.Threading.Timer? _watch;

    public static bool IsBreakLog(string name) => Regex.IsMatch(name, @"^break\b", RegexOptions.IgnoreCase);

    public static int Allowed()
    {
        var m = Hands.Data.Cfg("Break", "Minutes", "60").Trim();
        return double.TryParse(m, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) && v > 0 ? (int)(v * 60) : 3600;
    }

    private static DateTime? Read(string key) => Forms.FromStamp(Ini.Read(File, "Break", key, "").Trim());

    public static int UsedSecs()
    {
        CheckStale();
        int used = int.TryParse(Ini.Read(File, "Break", "Used", "0").Trim(), out var u) ? u : 0;
        if (Read("OpenSince") is { } open)
            used += (int)(DateTime.Now - open).TotalSeconds;
        return used;
    }

    public static int LeftSecs() => Allowed() - UsedSecs();

    public static string Fmt(int secs)
    {
        secs = Math.Max(secs, 0);
        return (secs / 60) + " m " + (secs % 60).ToString("00") + " s";
    }

    public static string Text()
    {
        int left = LeftSecs();
        var tail = left >= 0 ? Fmt(left) + " left" : "over by " + Fmt(-left);
        if (Read("OpenSince") is { } open)
            return "On break " + Fmt((int)(DateTime.Now - open).TotalSeconds) + ", " + tail;
        return "Break: " + tail + " (" + Fmt(UsedSecs()) + " of " + Allowed() / 60 + " m used)";
    }

    private static void CheckStale()
    {
        if (Read("Since") is { } since && (DateTime.Now - since).TotalHours >= 14)
            Reset();
    }

    public static void Reset()
    {
        Ini.DeleteSection(File, "Break");
        _watch?.Dispose();
        _watch = null;
    }

    public static void Begin(IntPtr win)
    {
        CheckStale();
        if (Ini.Read(File, "Break", "Since", "") == "")
            Ini.Write(File, "Break", "Since", Forms.Stamp(DateTime.Now));
        if (Ini.Read(File, "Break", "OpenSince", "") != "")
            End();
        Ini.Write(File, "Break", "OpenSince", Forms.Stamp(DateTime.Now));
        Ini.Write(File, "Break", "Win", win.ToInt64().ToString());
        Hands.Activity("Break started (" + Text() + ")");
        Watch();
    }

    /// <summary>Keeps watching an open break log (also after the app starts again).</summary>
    public static void Watch()
    {
        if (Ini.Read(File, "Break", "OpenSince", "") == "")
            return;
        _watch ??= new System.Threading.Timer(_ => Tick(), null, 2000, 2000);
    }

    private static void Tick()
    {
        if (Ini.Read(File, "Break", "OpenSince", "") == "")
        {
            _watch?.Dispose();
            _watch = null;
            return;
        }
        long.TryParse(Ini.Read(File, "Break", "Win", "0").Trim(), out var w);
        if (w == 0 || !Native.IsWindow(new IntPtr(w)))
            End();
    }

    public static void End()
    {
        if (Read("OpenSince") is not { } open)
            return;
        int secs = (int)(DateTime.Now - open).TotalSeconds;
        int used = int.TryParse(Ini.Read(File, "Break", "Used", "0").Trim(), out var u) ? u : 0;
        Ini.Write(File, "Break", "Used", (used + secs).ToString());
        Ini.DeleteKey(File, "Break", "OpenSince");
        Ini.DeleteKey(File, "Break", "Win");
        _watch?.Dispose();
        _watch = null;
        Hands.Activity("Break ended after " + Fmt(secs) + " (" + Text() + ")");
        Toast.Show("Break " + Fmt(secs) + ". " + Text(), 4000);
    }

    /// <summary>Change break time by hand: "45", "45:30", "15 left", "14:55 left". Null when it's not understood.</summary>
    public static int? ParseEdit(string v, int allowedMin)
    {
        var m = Regex.Match(v.Trim().ToLowerInvariant(), @"^(\d{1,3})(?:\s*:\s*(\d{1,2}))?\s*(min|mins|minutes)?\s*(left)?$");
        if (!m.Success)
            return null;
        int secs = int.Parse(m.Groups[1].Value) * 60 + (m.Groups[2].Success && m.Groups[2].Value != "" ? Math.Min(int.Parse(m.Groups[2].Value), 59) : 0);
        if (m.Groups[4].Value != "")
            secs = Math.Max(allowedMin * 60 - secs, 0);
        return secs;
    }

    public static void Edit()
    {
        int allowed = Allowed() / 60, before = UsedSecs();
        bool open = Ini.Read(File, "Break", "OpenSince", "") != "";
        var ans = Runner.Ask("Break time used so far this shift (you get " + allowed + " minutes).\nType minutes, like 45, or minutes and seconds, like 45:30.\nOr type the time left, like 15 left.\n" + (open ? "\nYou're on break now: it keeps counting on from this number.\n" : "") + "\n0 starts the shift's break time fresh.",
            "Break time", before / 60 + ":" + (before % 60).ToString("00"));
        if (ans is null)
            return;
        if (ParseEdit(ans, allowed) is not { } secs)
        {
            Toast.Box("Type minutes, like 45 (used), minutes and seconds, like 45:30, or 15 left.", "Break time");
            return;
        }
        if (Ini.Read(File, "Break", "Since", "") == "")
            Ini.Write(File, "Break", "Since", Forms.Stamp(DateTime.Now));
        Ini.Write(File, "Break", "Used", secs.ToString());
        if (open)
            Ini.Write(File, "Break", "OpenSince", Forms.Stamp(DateTime.Now));
        Hands.Activity("Break time changed by hand: " + Fmt(before) + " -> " + Fmt(secs) + " used (" + Text() + ")");
        Toast.Show(Text(), 3000);
    }
}
