using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Watchlog.Core;

/// <summary>
/// Reading and writing ini files the way AutoHotkey's IniRead / IniWrite do.
/// The app uses Windows' own profile functions (exactly what AutoHotkey
/// calls); tests use a copy in memory.
/// </summary>
public interface IIniStore
{
    string Read(string file, string section, string key, string fallback = "");
    void Write(string file, string section, string key, string value);
    void DeleteSection(string file, string section);
}

/// <summary>An ini store in memory, for tests.</summary>
public sealed class MemoryIniStore : IIniStore
{
    public Dictionary<string, Dictionary<string, Dictionary<string, string>>> Files { get; } = new(StringComparer.OrdinalIgnoreCase);

    public string Read(string file, string section, string key, string fallback = "") =>
        Files.TryGetValue(file, out var f) && f.TryGetValue(section, out var s) && s.TryGetValue(key, out var v) ? v : fallback;

    public void Write(string file, string section, string key, string value)
    {
        if (!Files.TryGetValue(file, out var f))
            Files[file] = f = new(StringComparer.OrdinalIgnoreCase);
        if (!f.TryGetValue(section, out var s))
            f[section] = s = new(StringComparer.OrdinalIgnoreCase);
        s[key] = value;
    }

    public void DeleteSection(string file, string section)
    {
        if (Files.TryGetValue(file, out var f))
            f.Remove(section);
    }
}

/// <summary>
/// The time saved counts (CountSaved in Watchlog): the day, the shift, the
/// shift count per item, the day's items and how long each log took.
/// Numbers only, in %LOCALAPPDATA%\Watchlog\time saved.ini.
/// </summary>
public static class TimeSavedWriter
{
    private static long[] Row(string s, int n)
    {
        var p = s.Split(',');
        var r = new long[n];
        for (int i = 0; i < n; i++)
            r[i] = i < p.Length && long.TryParse(p[i], NumberStyles.None, CultureInfo.InvariantCulture, out var v) ? v : 0;
        return r;
    }

    private static string Str(long[] r) => string.Join(",", r.Select(x => x.ToString(CultureInfo.InvariantCulture)));

    private static string ItemName(string name) => name.Replace("=", "-").Replace("\n", " ").Replace("\r", "").Trim();

    /// <summary>kind: "log", "login", "stamp" or "" (just keys and clicks). logMs: how long the log took, or null.</summary>
    public static void Count(IIniStore ini, string file, DateTime now, string kind, long keys, string name = "", long clicks = 0, long? logMs = null)
    {
        int col = kind switch { "log" => 0, "login" => 1, "stamp" => 2, _ => -1 };
        var day = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var d = Row(ini.Read(file, "Days", day), 6);
        if (col >= 0)
            d[col]++;
        d[3] += keys;
        d[4] += clicks;
        ini.Write(file, "Days", day, Str(d));
        if (ini.Read(file, "Info", "First") == "")
            ini.Write(file, "Info", "First", day);
        var last = ini.Read(file, "Shift", "Last");
        var sh = Row(ini.Read(file, "Shift", "Counts"), 6);
        bool ended = ini.Read(file, "Shift", "Ended", "0") is var e && e != "" && e != "0";
        var lastAt = Forms.FromStamp(last);
        if (last == "" || ended || lastAt is null || Forms.HoursBetween(lastAt.Value, now) >= 6)
        {
            sh = new long[6];
            ini.Write(file, "Shift", "Start", Forms.Stamp(now));
            ini.Write(file, "Shift", "Ended", "0");
            ini.DeleteSection(file, "ShiftItems");
            ini.DeleteSection(file, "ShiftTimes");
        }
        if (kind == "log" && name != "" && logMs is > 0 and < 900000)
        {
            var tn = ItemName(name);
            var tr = Row(ini.Read(file, "ShiftTimes", tn), 3);
            ini.Write(file, "ShiftTimes", tn, $"{tr[0] + 1},{tr[1] + logMs.Value},{Math.Max(tr[2], logMs.Value)}");
        }
        if (name != "")
        {
            var n = ItemName(name);
            var it = Row(ini.Read(file, "ShiftItems", n), 3);
            ini.Write(file, "ShiftItems", n, $"{it[0] + 1},{it[1] + keys},{it[2] + clicks}");
            var di = Row(ini.Read(file, "DayItems", day + "|" + n), 3);
            ini.Write(file, "DayItems", day + "|" + n, $"{di[0] + 1},{di[1] + keys},{di[2] + clicks}");
        }
        if (col >= 0)
            sh[col]++;
        sh[3] += keys;
        sh[4] += clicks;
        ini.Write(file, "Shift", "Counts", Str(sh));
        ini.Write(file, "Shift", "Last", Forms.Stamp(now));
    }
}

/// <summary>The shift journal (Journal / JournalWrite in Watchlog): one file per shift in Documents\Shift Journal.</summary>
public static class JournalWriter
{
    /// <summary>One entry: "HH:mm  Title  [kN]" then the log indented 7 spaces (mode "full"), or just the line (mode "counts").</summary>
    public static string Entry(DateTime now, string title, string text, long? keys, string mode = "full")
    {
        var entry = now.ToString("HH:mm", CultureInfo.InvariantCulture) + "  " + title + (keys is not null ? "  [k" + keys + "]" : "") + "\n";
        if (mode != "counts")
        {
            var body = text.Trim(' ', '\r', '\n').Replace("\r\n", "\n").Replace("\n", "\n       ");
            entry += "       " + body + "\n\n";
        }
        return entry;
    }

    private static int LastPos(string text, string needle)
    {
        int i = text.LastIndexOf(needle, StringComparison.OrdinalIgnoreCase);
        return i < 0 ? 0 : i + 1;
    }

    /// <summary>The latest journal file in a folder (from the last 3 days) and whether its shift is still going.</summary>
    public static (string File, bool Open) Latest(string dir, DateTime now)
    {
        string file = "";
        for (int i = 0; i < 3; i++)
        {
            var f = Path.Combine(dir, now.AddDays(-i).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".txt");
            if (File.Exists(f))
            {
                file = f;
                break;
            }
        }
        if (file == "")
            return ("", false);
        bool open = Forms.HoursBetween(File.GetLastWriteTime(file), now) < 6;
        if (open)
        {
            var text = IniFile.ReadText(file);
            open = LastPos(text, "=== Shift started") > LastPos(text, "=== Shift ended");
        }
        return (file, open);
    }

    /// <summary>Adds the entry to the shift's file, starting a new shift (and file) when none is going. False when it couldn't be written.</summary>
    public static bool Write(string dir, string entry, DateTime now, string pcName)
    {
        try
        {
            Directory.CreateDirectory(dir);
            var (file, open) = Latest(dir, now);
            if (!open)
            {
                file = Path.Combine(dir, now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".txt");
                entry = (File.Exists(file) ? "\n" : "") + "=== Shift started " + now.ToString("ddd MMM d, yyyy  HH:mm", CultureInfo.InvariantCulture)
                    + "  (" + pcName + ") ===\n\n" + entry;
            }
            Append(file, entry);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>AutoHotkey's FileAppend with "UTF-8": a byte order mark only when the file is new.</summary>
    public static void Append(string file, string text)
    {
        bool fresh = !File.Exists(file);
        using var fs = new FileStream(file, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
        var bytes = (fresh ? Encoding.UTF8.GetPreamble() : Array.Empty<byte>()).Concat(new UTF8Encoding(false).GetBytes(text)).ToArray();
        fs.Write(bytes, 0, bytes.Length);
    }
}

/// <summary>Boxes that remember (last used.ini [LastUsed]), recall boxes (remembered.ini) and open tables (last used.ini [Tables]).</summary>
public static class Remembered
{
    /// <summary>The last used values: last used.ini, or settings.ini [LastUsed] when that has none (before v3.3).</summary>
    public static Dictionary<string, string> LastUsed(string lastUsedFile, string settingsFile)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        IReadOnlyList<KeyValuePair<string, string>> sec = File.Exists(lastUsedFile) ? IniFile.Load(lastUsedFile).Section("LastUsed") : Array.Empty<KeyValuePair<string, string>>();
        if (sec.Count == 0 && File.Exists(settingsFile))
            sec = IniFile.Load(settingsFile).Section("LastUsed");
        foreach (var kv in sec)
            map.TryAdd(kv.Key, kv.Value);
        return map;
    }

    public static string RecallKey(string partner)
    {
        var k = Regex.Replace(partner, @"[=\r\n\[\]]", " ").Trim();
        return k.Length > 60 || k.StartsWith(';') ? "" : k;
    }

    /// <summary>What was last typed in the box when the other box held partner (yours, then the team's remembered.ini).</summary>
    public static string RecallGet(IIniStore ini, string recallFile, string teamRecallFile, string box, string partner)
    {
        var k = RecallKey(partner);
        if (k == "")
            return "";
        var v = ini.Read(recallFile, box, k);
        if (v == "" && teamRecallFile != "" && File.Exists(teamRecallFile))
            v = ini.Read(teamRecallFile, box, k);
        return v;
    }

    /// <summary>Keeps what is in a recall box for that partner. True when it changed.</summary>
    public static bool RecallPut(IIniStore ini, string recallFile, string box, string partner, string val)
    {
        var k = RecallKey(partner);
        if (k == "" || val == "" || val.Length > 200)
            return false;
        if (ini.Read(recallFile, box, k) == val)
            return false;
        ini.Write(recallFile, box, k, val);
        return true;
    }

    /// <summary>The open and closed tables this shift; forgotten after 14 hours.</summary>
    public static TablesState Tables(IIniStore ini, string lastUsedFile, DateTime now)
    {
        var st = new TablesState();
        var since = ini.Read(lastUsedFile, "Tables", "Since");
        if (since == "")
            return st;
        if (Forms.FromStamp(since) is { } at && Forms.HoursBetween(at, now) >= 14)
        {
            ini.DeleteSection(lastUsedFile, "Tables");
            return st;
        }
        foreach (var t in ini.Read(lastUsedFile, "Tables", "Open").Split('|'))
            if (t.Trim() != "")
                st.Open.Add(t.Trim());
        foreach (var t in ini.Read(lastUsedFile, "Tables", "Closed").Split('|'))
        {
            int p = t.IndexOf('@');
            if (p > 0)
                st.Closed[t[..p]] = t[(p + 1)..];
        }
        return st;
    }

    /// <summary>
    /// A finished log: a sentence with "Opened" opens the tables named in it,
    /// one with "Closed" closes them ([Tables] OpenWord / CloseWord). Returns
    /// what changed ("" when nothing), and saves it.
    /// </summary>
    public static string NoteTables(IIniStore ini, string lastUsedFile, string output, IReadOnlyList<string>? tables, string openWord, string closeWord, DateTime now)
    {
        if (tables is null)
            return "";
        TablesState? st = null;
        var names = new List<string>();
        foreach (var raw in output.Replace("\r\n", "\n").Split('\n'))
        {
            var line = raw;
            int p = line.IndexOf(" >> ", StringComparison.Ordinal);
            if (p >= 0)
                line = line[..p];
            foreach (var sentence in line.Split('.'))
            {
                bool isOpen = openWord != "" && Regex.IsMatch(sentence, @"\b" + Regex.Escape(openWord) + @"\b");
                bool isClose = closeWord != "" && Regex.IsMatch(sentence, @"\b" + Regex.Escape(closeWord) + @"\b");
                if (isOpen == isClose)
                    continue;
                foreach (var it in tables)
                {
                    if (!Regex.IsMatch(sentence, @"(?<![A-Za-z0-9])" + Regex.Escape(it) + @"(?![A-Za-z0-9])", RegexOptions.IgnoreCase))
                        continue;
                    st ??= Tables(ini, lastUsedFile, now);
                    int at = st.Open.FindIndex(n => n.Equals(it, StringComparison.OrdinalIgnoreCase));
                    if (isOpen)
                    {
                        if (at < 0)
                            st.Open.Add(it);
                        st.Closed.Remove(it);
                    }
                    else
                    {
                        if (at >= 0)
                            st.Open.RemoveAt(at);
                        st.Closed[it] = now.ToString("HH:mm", CultureInfo.InvariantCulture);
                    }
                    names.Add(it + (isOpen ? " open" : " closed"));
                }
            }
        }
        if (st is null)
            return "";
        var openList = string.Join("|", tables.Where(t => st.Open.Any(o => o.Equals(t, StringComparison.OrdinalIgnoreCase))));
        var closedList = string.Join("|", st.Closed.Select(kv => kv.Key + "@" + kv.Value));
        if (ini.Read(lastUsedFile, "Tables", "Since") == "")
            ini.Write(lastUsedFile, "Tables", "Since", Forms.Stamp(now));
        ini.Write(lastUsedFile, "Tables", "Open", openList);
        ini.Write(lastUsedFile, "Tables", "Closed", closedList);
        return string.Join(", ", names);
    }
}
