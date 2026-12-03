using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Watchlog.Core;

/// <summary>
/// What a form needs to know when it opens: the time, the boxes that
/// remember, the lists, what was copied, this PC's bay. Filled by the app;
/// tests fill it by hand.
/// </summary>
public sealed class FormContext
{
    public DateTime Now { get; init; } = DateTime.Now;

    /// <summary>last used.ini [LastUsed] (key and key.at), case-insensitive.</summary>
    public Dictionary<string, string> LastUsed { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, IReadOnlyList<string>> Lists { get; init; } = new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>The clipboard text, or "" when it is a log the app itself left there.</summary>
    public string CopiedText { get; init; } = "";

    /// <summary>settings.ini [Bays] for this PC, or "".</summary>
    public string PcBay { get; init; } = "";

    /// <summary>[ITrak] AuditMinutes (20).</summary>
    public int AuditMinutes { get; init; } = 20;

    /// <summary>The facial rec copies kept in memory: "alert" (8 digits) and "match" (a percent), or "".</summary>
    public Func<string, string> RecentCopy { get; init; } = _ => "";

    /// <summary>Open and closed tables this shift (last used.ini [Tables]).</summary>
    public TablesState Tables { get; init; } = new();
}

public sealed record FormCondition(string When, string Value);

/// <summary>One box on a form, read from {Name: option | option} the way Watchlog's ParseField does.</summary>
public sealed class FormField
{
    public required string Key { get; init; }
    public string Label { get; set; } = "";
    public string Hint { get; set; } = "";
    public string Placeholder { get; set; } = "XX";
    /// <summary>"", "time", "money", "percent" or "list" (a list you must pick from).</summary>
    public string Kind { get; set; } = "";
    public string? Default { get; set; }
    public List<string>? Items { get; set; }
    /// <summary>Which item a list opens on, from 1. 0 = nothing picked. null = the first.</summary>
    public int? Choose { get; set; }
    public bool Thousands { get; set; }
    public bool Under10k { get; set; }
    public bool Remember { get; set; }
    public bool AlertCopy { get; set; }
    public bool MatchCopy { get; set; }
    public bool FromCopy { get; set; }
    public string? After { get; set; }
    public int AfterMinutes { get; set; }
    public bool AutoGo { get; set; }
    public string? OnlyBox { get; set; }
    public string? OnlyValue { get; set; }
    public string? Recall { get; set; }
    public string? TableOrder { get; set; }
    public bool NextStep { get; set; }
    public bool Several { get; set; }
    public bool Caps { get; set; }
    public bool Tidy { get; set; }
    public bool Upper { get; set; }
    public List<FormCondition>? Conditions { get; set; }
    public string? Prefix { get; set; }
    public string? Suffix { get; set; }
    public string? NumberPrefix { get; set; }
    /// <summary>A value used without asking (a "saved" box from this shift, or this PC's bay).</summary>
    public string? SavedValue { get; set; }
    public string? AllOpenText { get; set; }
    public List<string>? AllOpenList { get; set; }

    public bool IsPickOnly => Kind == "list";
    public bool HasItems => Items is { Count: > 0 };
    public bool Hidden => After is not null;
    public int StartChoice => Choose ?? 1;
}

/// <summary>Open tables (opened this shift) and closed ones with the time they were logged closed.</summary>
public sealed class TablesState
{
    public List<string> Open { get; } = new();
    public Dictionary<string, string> Closed { get; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// Watchlog's form engine (ParseFields, ParseField, FillTemplate and the
/// value fixes in Collect), line by line, so the new app's forms make
/// exactly the same logs.
/// </summary>
public static partial class Forms
{
    private const RegexOptions I = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private static readonly StringComparison Ci = StringComparison.OrdinalIgnoreCase;

    [GeneratedRegex(@"\{([^{}]+)\}")]
    private static partial Regex BoxRx();

    [GeneratedRegex(@"\[([^\[\]]*)\]")]
    private static partial Regex GroupRx();

    /// <summary>The lists by name the way Watchlog keeps them: the main file's last line wins; my-templates.txt can't replace a team list.</summary>
    public static Dictionary<string, IReadOnlyList<string>> ListMap(TemplateSet set)
    {
        var map = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var l in set.Lists)
        {
            if (l.Source == "my-templates.txt" && map.ContainsKey(l.Name))
                continue;
            map[l.Name] = l.Items;
        }
        return map;
    }

    /// <summary>The text Watchlog runs for a code word: the wording, then " >> " and the daily log parts.</summary>
    public static string RunText(Template t) =>
        t.DailyLog.Count >= 3 ? t.Wording + " >> " + string.Join(" | ", t.DailyLog.Select(p => p.Trim())) : t.Wording;

    /// <summary>Every {box} in the text, once per name.</summary>
    public static List<FormField> ParseFields(string text, FormContext ctx)
    {
        var fields = new List<FormField>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match m in BoxRx().Matches(text))
        {
            var f = ParseField(m.Groups[1].Value, ctx);
            if (seen.Add(f.Key))
                fields.Add(f);
        }
        return fields;
    }

    private static string Last(FormContext ctx, string key) => ctx.LastUsed.TryGetValue(key, out var v) ? v : "";

    public static bool IsTimeStamp(string v) => Regex.IsMatch(v, @"^\d{14}$");

    public static DateTime? FromStamp(string v) =>
        IsTimeStamp(v) && DateTime.TryParseExact(v, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    public static string Stamp(DateTime d) => d.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);

    public static FormField ParseField(string spec, FormContext ctx)
    {
        int c = spec.IndexOf(':');
        var key = (c >= 0 ? spec[..c] : spec).Trim();
        var f = new FormField { Key = key, Label = key };
        if (c < 0)
            return f;
        var items = new List<string>();
        bool pick = false;
        string hint = "";
        foreach (var raw in spec[(c + 1)..].Split('|'))
        {
            var opt = raw.Trim();
            var low = opt.ToLowerInvariant();
            Match m;
            if (opt == "")
                continue;
            if (low == "now")
            {
                f.Kind = "time"; f.Default = ctx.Now.ToString("HH:mm"); f.Placeholder = "XX:XX";
            }
            else if ((m = Regex.Match(low, @"^now\s*\+\s*(\d+)$")).Success)
            {
                f.Kind = "time"; f.Default = ctx.Now.AddMinutes(int.Parse(m.Groups[1].Value)).ToString("HH:mm"); f.Placeholder = "XX:XX";
            }
            else if (low == "time")
            {
                f.Kind = "time"; f.Placeholder = "XX:XX"; hint = "  (e.g. 2130)";
            }
            else if (low == "thousands")
            {
                f.Thousands = true; hint = "  (e.g. 3.3 = 3,300)";
            }
            else if (low == "under10k")
            {
                f.Under10k = true; hint = "  (e.g. 12 = 12,000)";
            }
            else if (low == "money")
            {
                f.Kind = "money"; f.Placeholder = "XX,XXX"; hint = "  (e.g. 10000)";
            }
            else if (low == "percent")
            {
                f.Kind = "percent"; f.Placeholder = "XX%"; hint = "  (e.g. 67)";
            }
            else if (low == "clip")
            {
                f.Default = NumberFromCopy(ctx.CopiedText);
                hint = "  (copy it first to auto-fill)";
            }
            else if (low == "alertcopy")
            {
                f.Remember = true; f.AlertCopy = true;
                var lastA = Last(ctx, key);
                var copied = ctx.RecentCopy("alert");
                // 4.1.0: no SAME / LOWER check against the last one logged (Jakob: it only slowed ;face down)
                if (copied != "")
                {
                    f.Default = copied;
                    hint = "  (copied)";
                }
                else
                    hint = lastA != "" ? "  (last logged: " + lastA + "; copy the new one first)" : "  (copy it first to auto-fill)";
            }
            else if (low == "matchcopy")
            {
                f.Kind = "percent"; f.Placeholder = "XX%"; f.MatchCopy = true;
                var copied = ctx.RecentCopy("match");
                f.Default = copied;
                hint = copied != "" ? "  (copied)" : "  (copy it first to auto-fill, e.g. 65)";
            }
            else if (low == "fromcopy")
            {
                f.FromCopy = true;
            }
            else if ((m = Regex.Match(opt, @"^after\s+(.+?)(?:\s*\+\s*(\d+))?$", I)).Success)
            {
                f.Kind = "time"; f.Placeholder = "XX:XX"; f.After = m.Groups[1].Value.Trim();
                f.AfterMinutes = m.Groups[2].Success && m.Groups[2].Value != "" ? int.Parse(m.Groups[2].Value) : ctx.AuditMinutes;
            }
            else if (low == "auto")
            {
                f.AutoGo = true;
            }
            else if ((m = Regex.Match(opt, @"^only\s+(.+?)\s*=\s*(.+)$", I)).Success)
            {
                f.OnlyBox = m.Groups[1].Value.Trim(); f.OnlyValue = m.Groups[2].Value.Trim();
            }
            else if ((m = Regex.Match(opt, @"^recall\s+(.+)$", I)).Success)
            {
                f.Recall = m.Groups[1].Value.Trim(); hint = "  (remembered for each " + f.Recall + ")";
            }
            else if (low == "openfirst" || low == "closedfirst")
            {
                f.TableOrder = low;
            }
            else if (low == "last")
            {
                f.Remember = true;
                f.Default = Last(ctx, key);
                if (key.Equals("Bay", Ci) && ctx.PcBay != "")
                {
                    f.Default = ctx.PcBay; f.SavedValue = ctx.PcBay;
                }
            }
            else if (low == "saved")
            {
                f.Remember = true;
                f.Default = Last(ctx, key);
                if (f.Default != "" && FromStamp(Last(ctx, key + ".at")) is { } at && HoursBetween(at, ctx.Now) < 14)
                    f.SavedValue = f.Default;
                if (key.Equals("Bay", Ci) && ctx.PcBay != "")
                {
                    f.Default = ctx.PcBay; f.SavedValue = ctx.PcBay;
                }
            }
            else if (low == "next")
            {
                f.Remember = true; f.NextStep = true;
            }
            else if (low == "pick")
                pick = true;
            else if (low == "several")
                f.Several = true;
            else if (low == "caps")
                f.Caps = true;
            else if (low == "tidy")
                f.Tidy = true;
            else if (low == "upper")
                f.Upper = true;
            else if (opt.StartsWith('@') && ctx.Lists.TryGetValue(opt[1..], out var list))
                items.AddRange(list);
            else if ((m = Regex.Match(opt, @"^if\s+(.+?)\s*=\s*(.*)$", I)).Success)
            {
                f.Conditions ??= new();
                f.Conditions.Add(new FormCondition(m.Groups[1].Value, m.Groups[2].Value));
            }
            else if (low.StartsWith("blank="))
                f.Placeholder = opt[6..];
            else if (low.StartsWith("prefix="))
                f.Prefix = opt[7..];
            else if (low.StartsWith("suffix="))
                f.Suffix = opt[7..];
            else if (low.StartsWith("numberprefix="))
                f.NumberPrefix = opt[13..];
            else
                items.Add(opt);
        }
        // openfirst / closedfirst: the tables logged open this shift first (or last)
        if (items.Count > 0 && f.TableOrder is not null)
        {
            var st = ctx.Tables;
            if (st.Open.Count > 0)
            {
                var known = items.Where(it => st.Open.Any(o => o.Equals(it, Ci))).ToList();
                var others = items.Where(it => !st.Open.Any(o => o.Equals(it, Ci))).ToList();
                items = f.TableOrder == "openfirst" ? known.Concat(others).ToList() : others.Concat(known).ToList();
                if (f.TableOrder == "openfirst" && f.Several && known.Count > 1)
                {
                    f.AllOpenText = "All open (" + string.Join(", ", known) + ")";
                    f.AllOpenList = known;
                    items.Insert(0, f.AllOpenText);
                }
            }
        }
        if (items.Count > 0)
        {
            f.Items = items;
            if (pick)
                f.Kind = "list";
            else
                hint = "  (pick or type)";
            if (f.FromCopy)
            {
                int at = TitleFromCopy(items, ctx.CopiedText);
                if (at > 0)
                {
                    f.Choose = at;
                    hint = "  (from the copied text)";
                }
            }
            if (f.Conditions is not null && f.Choose is null)
                f.Choose = 0;
            if (f.NextStep)
            {
                var lastVal = Last(ctx, key);
                f.Choose = 1;
                for (int i = 0; i < items.Count; i++)
                    if (items[i].Equals(lastVal, Ci))
                        f.Choose = (i + 1) % items.Count + 1;
            }
        }
        f.Hint = hint;
        f.Label = key + hint;
        return f;
    }

    /// <summary>AutoHotkey's DateDiff in hours: whole hours, cut toward zero.</summary>
    public static double HoursBetween(DateTime a, DateTime b) => Math.Truncate((b - a).TotalHours);

    /// <summary>
    /// What a copy from the facial rec page gives ;face: the alert # and/or the
    /// match %, "" for what it doesn't have. A bare 8-digit number (a # in front
    /// is fine) is an alert #; "65%", "65 %" or "Match: 65.4%" is a match. A
    /// longer copy (up to 300 characters) works too: the number after the word
    /// Alert, and the one percentage in it, so one copy can bring both.
    /// </summary>
    public static (string Alert, string Match) FaceCopies(string text)
    {
        text = (text ?? "").Trim();
        if (text == "" || text.Length > 300)
            return ("", "");
        string alert = "", match = "";
        if (Regex.Match(text, @"^(?:alert\s*)?(?:#|no\.?)?\s*:?\s*(\d{8})$", I) is { Success: true } a)
            alert = a.Groups[1].Value;
        else if (Regex.Match(text, @"\balert\b\s*(?:#|no\.?|id|number)?\s*:?\s*#?\s*(\d{5,10})(?!\d)", I) is { Success: true } la)
            alert = la.Groups[1].Value;
        var ps = Regex.Matches(text, @"(?<![\d.])(\d{1,3}(?:\.\d+)?)\s*%");
        if (ps.Count == 1 && double.TryParse(ps[0].Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var pv) && pv <= 100)
            match = ps[0].Groups[1].Value;
        return (alert, match);
    }

    /// <summary>A plain number (4 to 8 digits) from a copy; a longer copy works if it has exactly one.</summary>
    public static string NumberFromCopy(string text)
    {
        text = text.Trim();
        if (Regex.IsMatch(text, @"^\d{4,8}$"))
            return text;
        if (text.Length > 500)
            return "";
        var ms = Regex.Matches(text, @"(?<!\d)\d{4,8}(?!\d)");
        return ms.Count == 1 ? ms[0].Value : "";
    }

    /// <summary>Which item (a job title) appears in the copied text, from 1; the longest wins. 0 = none.</summary>
    public static int TitleFromCopy(IReadOnlyList<string> items, string text)
    {
        if (text.Length > 2000)
            return 0;
        int best = 0, bestLen = 0;
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            if (it.Length > bestLen && Regex.IsMatch(text, @"(?<![A-Za-z0-9_])" + Regex.Escape(it) + @"(?![A-Za-z0-9_])", I))
            {
                best = i + 1;
                bestLen = it.Length;
            }
        }
        return best;
    }

    /// <summary>The finished log: boxes filled in, empty [groups] left out, a/an fixed.</summary>
    public static string FillTemplate(string text, IReadOnlyList<FormField> fields, IReadOnlyList<string> vals)
    {
        var byKey = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; i < fields.Count; i++)
            byKey[fields[i].Key] = vals[i];
        // [ ... ] groups: left out when every box in them is empty
        int pos = 0;
        Match g;
        while ((g = GroupRx().Match(text, pos)).Success)
        {
            bool keep = false;
            foreach (Match fm in BoxRx().Matches(g.Groups[1].Value))
            {
                var k = KeyOf(fm.Groups[1].Value);
                if (byKey.TryGetValue(k, out var v) && v != "")
                    keep = true;
            }
            var inner = keep ? g.Groups[1].Value : "";
            text = text[..g.Index] + inner + text[(g.Index + g.Length)..];
            pos = g.Index + inner.Length;
        }
        var sb = new StringBuilder();
        pos = 0;
        foreach (Match m in BoxRx().Matches(text))
        {
            var key = KeyOf(m.Groups[1].Value);
            sb.Append(text, pos, m.Index - pos);
            byKey.TryGetValue(key, out var val);
            val ??= "";
            if (val == "" && sb.Length > 0 && sb[^1] == ' ')
                sb.Length--;
            sb.Append(val);
            pos = m.Index + m.Length;
        }
        sb.Append(text, pos, text.Length - pos);
        return FixArticles(sb.ToString().Trim(' '));
    }

    private static string KeyOf(string spec)
    {
        int c = spec.IndexOf(':');
        return (c >= 0 ? spec[..c] : spec).Trim();
    }

    /// <summary>"a/an employee" -> "an employee", "a/an guest" -> "a guest".</summary>
    public static string FixArticles(string s)
    {
        int pos = 0;
        Match m;
        while ((m = Regex.Match(s[pos..], @"a/an (\S)")).Success)
        {
            int p = pos + m.Index;
            var art = "aeiouAEIOU".Contains(m.Groups[1].Value[0]) ? "an" : "a";
            s = s[..p] + art + s[(p + 4)..];
            pos = p + art.Length;
        }
        return s;
    }

    /// <summary>["BJ205", "BJ206", "RO204"] -> "BJ205, BJ206 and RO204".</summary>
    public static string JoinList(IReadOnlyList<string> items)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < items.Count; i++)
            sb.Append(i == 0 ? "" : i == items.Count - 1 ? " and " : ", ").Append(items[i]);
        return sb.ToString();
    }

    /// <summary>2130 -> 21:30, 930 -> 09:30, 21:30 stays.</summary>
    public static string FixTime(string s)
    {
        s = s.Trim();
        // 21.30 or 21;30 (a slipped key) read as 21:30
        if (Regex.IsMatch(s, @"^\d{1,2}[.;]\d{2}$"))
            s = s.Replace('.', ':').Replace(';', ':');
        if (Regex.IsMatch(s, @"^\d{3,4}$"))
        {
            if (s.Length == 3)
                s = "0" + s;
            s = s[..2] + ":" + s[2..];
        }
        return s;
    }

    /// <summary>A time plus minutes, past midnight too. "" when the text isn't a time.</summary>
    public static string TimePlus(string s, int mins)
    {
        var m = Regex.Match(FixTime(s), @"^(\d{1,2}):(\d{2})$");
        if (!m.Success)
            return "";
        int h = int.Parse(m.Groups[1].Value), mi = int.Parse(m.Groups[2].Value);
        if (h > 23 || mi > 59)
            return "";
        int t = (((h * 60 + mi + mins) % 1440) + 1440) % 1440;
        return $"{t / 60:00}:{t % 60:00}";
    }

    /// <summary>An amount under 10,000 is in thousands (12 -> 12000, 12.5 -> 12500); anything else stays.</summary>
    public static string Under10k(string s)
    {
        var t = s.Trim().Replace("$", "").Replace(",", "");
        if (!Regex.IsMatch(t, @"^\d*\.?\d+$"))
            return s;
        var v = double.Parse(t, CultureInfo.InvariantCulture);
        if (v <= 0 || v >= 10000)
            return s;
        v *= 1000;
        return Math.Abs(v - Math.Round(v)) < 0.005 ? ((long)Math.Round(v)).ToString(CultureInfo.InvariantCulture) : v.ToString("0.00", CultureInfo.InvariantCulture);
    }

    /// <summary>10000 -> 10,000.</summary>
    public static string FixMoney(string s)
    {
        s = s.Trim().Replace("$", "").Replace(",", "");
        if (Regex.IsMatch(s, @"^\d+(\.\d+)?$"))
        {
            var parts = s.Split('.');
            var whole = Regex.Replace(parts[0], @"\B(?=(\d{3})+$)", ",");
            s = whole + (parts.Length > 1 ? "." + parts[1] : "");
        }
        return s;
    }

    /// <summary>bvs -> BVs, bvs divert -> BVs/Divert; anything else without brackets.</summary>
    public static string PadNote(string words)
    {
        var plain = Regex.Replace(words, "[()]", "").Trim();
        var r = plain.ToLowerInvariant();
        if (r == "")
            return "";
        if (r.Contains("div") || r == "bvd")
            return "BVs/Divert";
        if (r == "bv" || r == "bvs")
            return "BVs";
        return plain;
    }

    /// <summary>
    /// A box's value as it goes into the log (Collect in Watchlog): a number
    /// typed in a list picks the item ending in it, empty keeps the
    /// placeholder, then the time, money, percent, caps, tidy, prefix,
    /// suffix, upper and number prefix fixes.
    /// </summary>
    public static string Value(FormField f, string text, bool shown = true)
    {
        var v = text.Trim();
        if (f.OnlyBox is not null && !shown)
            v = "";
        if (f.AllOpenText is not null && f.AllOpenList is not null && v == f.AllOpenText)
            v = JoinList(f.AllOpenList);
        if (f.Items is not null && Regex.IsMatch(v, @"^\d+$"))
        {
            var hits = f.Items.Where(it => Regex.IsMatch(it, @"^\D*" + v + "$")).ToList();
            if (hits.Count == 1)
                v = hits[0];
        }
        if (v == "")
            return f.Placeholder;
        if (f.Kind == "time")
            v = FixTime(v);
        else if (f.Kind == "money")
        {
            // 10k, 1.5k, $12.5K: thousands, the way the call pad reads them
            bool saidK = false;
            if (Regex.Match(v.Replace("$", "").Replace(",", ""), @"^(\d+(?:\.\d+)?)\s*k$", I) is { Success: true } km)
            {
                v = ((long)Math.Round(double.Parse(km.Groups[1].Value, CultureInfo.InvariantCulture) * 1000, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture);
                saidK = true;
            }
            if (!saidK && f.Thousands && Regex.IsMatch(v.Replace("$", ""), @"^\d*\.\d+$"))
                v = ((long)Math.Round(double.Parse(v.Replace("$", ""), CultureInfo.InvariantCulture) * 1000, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture);
            if (f.Under10k && !saidK)
                v = Under10k(v);
            v = FixMoney(v);
        }
        else if (f.Kind == "percent")
            v = v.TrimEnd('%') + "%";
        if (f.Caps)
        {
            if (Regex.IsMatch(f.Key, "machine|nrt|atm", I))
            {
                v = Regex.Replace(v, @"(?<![A-Za-z0-9])n(?=\d(?!\d))", "NRT", I);
                v = Regex.Replace(v, @"(?<![A-Za-z0-9])a(?=\d(?!\d))", "ATM", I);
            }
            v = Regex.Replace(v, @"([A-Za-z0-9_]*\d[A-Za-z0-9_]*)", m => m.Value.ToUpperInvariant());
        }
        if (f.Tidy)
            v = PadNote(v);
        if (f.Prefix is not null)
            v = f.Prefix + v;
        if (f.Suffix is not null)
            v += f.Suffix;
        if (f.Upper)
            v = v.ToUpperInvariant();
        if (f.NumberPrefix is not null && Regex.IsMatch(v, @"^\d"))
            v = f.NumberPrefix + v;
        return v;
    }

    /// <summary>"if" options: the value to fill while another box starts with the text, or "".</summary>
    public static string ConditionValue(FormField f, IEnumerable<string> otherBoxTexts)
    {
        if (f.Conditions is null)
            return "";
        var others = otherBoxTexts.Select(t => t.Trim()).ToList();
        foreach (var cond in f.Conditions)
            if (others.Any(t => t.StartsWith(cond.When, Ci)))
                return cond.Value;
        return "";
    }

    /// <summary>Pick-or-type lists: the first item that starts with what was typed and is longer, or null.</summary>
    public static string? Complete(IReadOnlyList<string> items, string typed)
    {
        if (typed == "")
            return null;
        return items.FirstOrDefault(it => it.Length > typed.Length && it.StartsWith(typed, Ci));
    }
}

/// <summary>"wording >> Location | Topic | Reference [| end | new]": how a finished code word fills an iTrak daily log.</summary>
public sealed record DailyLogFill(string Synopsis, string Location, string Topic, string Reference, bool End, bool New, bool Audit, IReadOnlyList<string> Parts);

public static partial class DailyLogFills
{
    [GeneratedRegex(@" >> [^\r\n]*")]
    private static partial Regex TailRx();

    /// <summary>The fill for a finished log, or null when it has no " >> " with three parts.</summary>
    public static DailyLogFill? Read(string output)
    {
        int i = output.LastIndexOf(" >> ", StringComparison.Ordinal);
        if (i < 0)
            return null;
        var parts = output[(i + 4)..].Split('|');
        if (parts.Length < 3)
            return null;
        var syn = Wording(output);
        bool end = false, isNew = false;
        for (int k = 3; k < parts.Length; k++)
        {
            var extra = parts[k].Trim().ToLowerInvariant();
            if (extra == "end")
                end = true;
            else if (extra == "new")
                isNew = true;
        }
        bool audit = parts[0].Trim().Equals("audit", StringComparison.OrdinalIgnoreCase);
        return new DailyLogFill(syn, parts[0].Trim(), parts[1].Trim(), parts[2].Trim(), end, isNew, audit, parts.Select(p => p.Trim()).ToList());
    }

    /// <summary>Just the wording (every " >> ..." taken off).</summary>
    public static string Wording(string output) => TailRx().Replace(output, "").Trim();

    /// <summary>%pit% and %slots% in a Location, Topic or Reference, looked up in @pit and @slots. ok = false when one couldn't be told.</summary>
    public static string Derive(string s, string syn, IReadOnlyDictionary<string, IReadOnlyList<string>> lists, out bool ok)
    {
        ok = true;
        if (s.Contains("%pit%", StringComparison.Ordinal))
        {
            var v = "";
            if (lists.TryGetValue("tables", out var tables))
            {
                foreach (var it in tables)
                {
                    var d = Regex.Match(it, @"\d");
                    if (Regex.IsMatch(syn, @"(?<![A-Za-z0-9])" + it + @"(?![A-Za-z0-9])", RegexOptions.IgnoreCase) && d.Success)
                    {
                        v = ListMapGet(lists, "pit", d.Value);
                        break;
                    }
                }
            }
            if (v == "")
                ok = false;
            s = s.Replace("%pit%", v);
        }
        if (s.Contains("%slots%", StringComparison.Ordinal))
        {
            var v = "";
            var m = Regex.Match(syn, @"(?<![A-Za-z0-9])([A-Za-z])\d{3,5}(?!\d)");
            if (m.Success)
                v = ListMapGet(lists, "slots", m.Groups[1].Value);
            if (v == "")
                ok = false;
            s = s.Replace("%slots%", v);
        }
        return s;
    }

    /// <summary>In a list like @slots = A=Alpha Slots | B=Bravo Slots, the text after key=.</summary>
    public static string ListMapGet(IReadOnlyDictionary<string, IReadOnlyList<string>> lists, string name, string key)
    {
        if (!lists.TryGetValue(name, out var items))
            return "";
        foreach (var it in items)
        {
            int p = it.IndexOf('=');
            if (p > 0 && it[..p].Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
                return it[(p + 1)..].Trim();
        }
        return "";
    }
}
