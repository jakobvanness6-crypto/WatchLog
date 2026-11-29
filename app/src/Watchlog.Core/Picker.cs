using System.Text;
using System.Text.RegularExpressions;

namespace Watchlog.Core;

/// <summary>One row of the quick picker: a code word ("t") or a full daily log ("e").</summary>
public sealed class PickItem
{
    public required char Kind { get; init; }
    public required string Title { get; init; }
    public string Trigger { get; init; } = "";
    public Template? Template { get; init; }
    public FullLog? FullLog { get; init; }
    /// <summary>"pin", "recent" or "" (why it's near the top when nothing is typed).</summary>
    public string Tag { get; set; } = "";
    public bool Pinned { get; set; }

    /// <summary>The name a pick is remembered by, the same as Watchlog's PickKey: "t:;jack" or "e:break".</summary>
    public string Key =>
        (Kind == 'e' ? "e:" + Title : "t:" + Trigger).Replace("|", " ").Replace("=", "-").Trim().ToLowerInvariant();
}

/// <summary>
/// The quick picker's list and search, the same rules as Watchlog's
/// PickerFind / WordScore (Ctrl+Alt+Space): pins, then recent, then full
/// daily logs, then code words when nothing is typed; when typing, every
/// word must match and shortcut matches beat first letters, names, wording.
/// </summary>
public static partial class Picker
{
    [GeneratedRegex("[^a-z0-9#]+")]
    private static partial Regex NotWord();

    public static List<PickItem> AllItems(TemplateSet set)
    {
        var all = new List<PickItem>();
        foreach (var e in set.FullLogs)
            all.Add(new PickItem { Kind = 'e', Title = e.Name, FullLog = e });
        foreach (var t in set.Templates)
            all.Add(new PickItem { Kind = 't', Title = t.Title, Trigger = t.Trigger, Template = t });
        return all;
    }

    public static int WordScore(string w, string trig, string name, string body, string inits)
    {
        if (trig == w)
            return 100;
        if (w.Length >= 2 && inits.Length >= 2 && inits == w)
            return 70;
        if (trig.StartsWith(w, StringComparison.Ordinal))
            return 60;
        if (w.Length >= 2 && inits.Length >= 2 && inits.StartsWith(w, StringComparison.Ordinal))
            return 45;
        if (name.Contains(" " + w, StringComparison.Ordinal))
            return 40;
        if (trig.Contains(w, StringComparison.Ordinal) || name.Contains(w, StringComparison.Ordinal))
            return 20;
        if (body.Contains(" " + w, StringComparison.Ordinal))
            return 10;
        if (body.Contains(w, StringComparison.Ordinal))
            return 5;
        return 0;
    }

    private static string Words(string s) => NotWord().Replace(s.ToLowerInvariant(), " ");

    public static List<PickItem> Find(string query, IReadOnlyList<PickItem> all, IReadOnlyList<string> pins, IReadOnlyList<string> recent, IReadOnlyDictionary<string, int> uses)
    {
        var words = Words(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var byKey = new Dictionary<string, PickItem>();
        foreach (var it in all)
            byKey.TryAdd(it.Key, it);
        var rows = new List<PickItem>();
        if (words.Length == 0)
        {
            var shown = new HashSet<string>();
            foreach (var k in pins)
            {
                if (byKey.TryGetValue(k, out var it) && shown.Add(k))
                {
                    it.Pinned = true;
                    it.Tag = "pin";
                    rows.Add(it);
                }
            }
            foreach (var k in recent)
            {
                if (byKey.TryGetValue(k, out var it) && shown.Add(k))
                {
                    it.Pinned = false;
                    it.Tag = "recent";
                    rows.Add(it);
                }
            }
            foreach (var it in all)
            {
                if (shown.Add(it.Key))
                {
                    it.Pinned = false;
                    it.Tag = "";
                    rows.Add(it);
                }
            }
            return rows;
        }

        var scored = new List<(PickItem It, int Score, int Order)>();
        int order = 0;
        foreach (var it in all)
        {
            string trig, name, body;
            if (it.Kind == 'e')
            {
                var e = it.FullLog!;
                trig = "";
                name = " " + Words(e.Name);
                body = " " + Words($"{e.Location} {e.Topic} {e.Reference} {e.Synopsis}");
            }
            else
            {
                var t = it.Template!;
                trig = NotWord().Replace(t.Trigger.ToLowerInvariant(), "");
                name = " " + Words(t.Name != "" ? t.Name : t.Trigger);
                body = " " + Words(t.Wording + " " + string.Join(" ", t.DailyLog));
            }
            var inits = new StringBuilder();
            foreach (var nw in name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries))
                inits.Append(nw[0]);
            int score = 0;
            foreach (var w in words)
            {
                int s = WordScore(w, trig, name, body, inits.ToString());
                if (s == 0)
                {
                    score = -1;
                    break;
                }
                score += s;
            }
            if (score < 0)
                continue;
            it.Pinned = pins.Contains(it.Key);
            it.Tag = "";
            score += Math.Min(uses.TryGetValue(it.Key, out var u) ? u : 0, 30) / 5 + (it.Pinned ? 3 : 0);
            scored.Add((it, score, order++));
        }
        rows.AddRange(scored.OrderByDescending(x => x.Score).ThenBy(x => x.Order).Select(x => x.It));
        return rows;
    }

    // ---- Pins (picker pins.txt beside templates.txt) and recent (picker.ini) ----

    public static List<string> ReadPins(string file)
    {
        var pins = new List<string>();
        try
        {
            if (File.Exists(file))
            {
                foreach (var raw in IniFile.ReadText(file).Split('\n'))
                {
                    var k = raw.Trim().ToLowerInvariant();
                    if (k != "" && k[0] != '#' && !pins.Contains(k))
                        pins.Add(k);
                }
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return pins;
    }

    /// <summary>Writes picker pins.txt the way Watchlog does (its SavePins). True when saved.</summary>
    public static bool SavePins(string file, IEnumerable<string> pins)
    {
        var sb = new StringBuilder();
        sb.Append("# Watchlog: pinned templates for the finder (Ctrl+Alt+Space).\r\n");
        sb.Append("# Ctrl+P in the finder pins or unpins. t: = a code word, e: = a full-entry daily log.\r\n");
        foreach (var k in pins)
            sb.Append(k).Append("\r\n");
        try
        {
            File.WriteAllText(file, sb.ToString(), new UTF8Encoding(true));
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

    public static List<string> ReadRecent(IniFile pickerIni) =>
        pickerIni.Get("Recent", "List").Split('|').Select(k => k.Trim()).Where(k => k != "").Distinct().ToList();

    public static Dictionary<string, int> ReadUses(IniFile pickerIni)
    {
        var uses = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in pickerIni.Section("Uses"))
        {
            if (int.TryParse(kv.Value, out var n))
                uses[kv.Key] = n;
        }
        return uses;
    }

    /// <summary>A code word as it's typed: Watchlog's [Triggers] Prefix= swaps the leading ; (TrigKey).</summary>
    /// <summary>Puts a run on the recent list (newest first, 10 at most) and counts it (NotePick in Watchlog).</summary>
    public static void NotePick(IIniStore ini, string pickerFile, string key, IReadOnlyList<string> recentNow)
    {
        if (key is "t:" or "e:")
            return;
        var list = new List<string> { key };
        for (int i = 0; i < recentNow.Count && i < 10; i++)
            if (recentNow[i] != key && list.Count < 10)
                list.Add(recentNow[i]);
        ini.Write(pickerFile, "Recent", "List", string.Join("|", list));
        int n = int.TryParse(ini.Read(pickerFile, "Uses", key, "0"), out var u) ? u : 0;
        ini.Write(pickerFile, "Uses", key, (n + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    public static string Typed(string trigger, string prefix) =>
        prefix != "" && prefix != ";" && trigger.StartsWith(';') ? prefix + trigger[1..] : trigger;
}
