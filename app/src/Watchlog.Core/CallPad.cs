using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Watchlog.Core;

/// <summary>One fill row from the pad: a machine fill (machine, amount, note) or a table (table, amount).</summary>
public sealed record PadRow(string? Machine = null, string? Table = null, string? Amount = null, string? Note = null);

public sealed record PadJack(string Machine, string Amount, string Window);

/// <summary>What the call pad can tell a form (PadHints / PadShortcut in Watchlog).</summary>
public sealed class PadHints
{
    public string? Machine, Table, Money, Alert, Time, Paid, Asset, Reason, Account;
    public List<PadRow> Fills { get; set; } = new();
    public List<PadRow> Rows { get; set; } = new();
    public PadJack? Jack;
    public List<string>? Opened, Closed;
    /// <summary>The line had everything, so the log goes in without waiting for Enter.</summary>
    public bool Go;
    /// <summary>How many boxes the pad must fill before Go counts (null = any).</summary>
    public int? Expect;
    /// <summary>Any other code word first on the pad: the words after it fill the boxes in order.</summary>
    public List<string>? Words;
    public bool Generic;

    public bool Any => Machine != null || Table != null || Money != null || Alert != null || Time != null || Paid != null
        || Asset != null || Reason != null || Account != null || Fills.Count > 0 || Rows.Count > 0 || Jack != null || Opened != null || Generic;
}

/// <summary>A code word found first on the pad, and what it says.</summary>
public sealed record PadShortcutResult(string Trigger, PadHints? Hints);

/// <summary>
/// The call pad's reading (PadHints, PadParse, PadShortcut and helpers in
/// Watchlog), so a call jotted on the pad fills the same boxes.
/// </summary>
public static partial class CallPad
{
    private const RegexOptions I = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    public static string PadMoney(string num, string k)
    {
        var v = double.Parse(num.Replace(",", ""), CultureInfo.InvariantCulture);
        if (k != "")
            v *= 1000;
        return Num(v);
    }

    private static string Num(double v) =>
        v == Math.Floor(v) ? ((long)v).ToString(CultureInfo.InvariantCulture) : v.ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>"5.5" -> 5500 (small), "5k" -> 5000, "11421.11" stays. "" when it isn't an amount.</summary>
    public static string PadAmount(string tok, bool small = false)
    {
        var t = tok.Replace("$", "").Replace(",", "");
        var m = Regex.Match(t, @"^(\d+(?:\.\d+)?)(k?)$", I);
        if (!m.Success)
            return "";
        var v = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        if (m.Groups[2].Value != "" || (small && v < 100))
            v *= 1000;
        return Num(v);
    }

    /// <summary>A table typed as 205, bj205 or BJ205: the table in the @tables list ("" if none or two match).</summary>
    public static string PadTable(string tok, IReadOnlyList<string>? tables)
    {
        if (tables is null)
            return "";
        string hit = "";
        foreach (var it in tables)
        {
            if (it.Equals(tok, StringComparison.OrdinalIgnoreCase))
                return it;
            if (Regex.IsMatch(tok, @"^\d+$") && Regex.IsMatch(it, @"^\D*" + tok + "$"))
            {
                if (hit != "")
                    return "";
                hit = it;
            }
        }
        return hit;
    }

    /// <summary>One pad line with several machine fills, cut into one piece per machine.</summary>
    public static List<string> SplitFills(string line)
    {
        var starts = new List<int>();
        foreach (Match m in Regex.Matches(line, @"(?<![A-Za-z0-9_/$.])(?:nrt|atm|n|a)\s*\d\s+\$?\d", I))
            starts.Add(m.Index);
        if (starts.Count == 0 || starts[0] != 0)
            starts.Insert(0, 0);
        var parts = new List<string>();
        for (int i = 0; i < starts.Count; i++)
        {
            var piece = i < starts.Count - 1 ? line[starts[i]..starts[i + 1]] : line[starts[i]..];
            piece = Regex.Replace(piece.Trim(), @"(?:\s*(?:,|;|&|\+|\band\b))+$", "", I);
            piece = piece.Trim(' ', '\t', ',', ';');
            if (piece != "")
                parts.Add(piece);
        }
        return parts;
    }

    /// <summary>Shorthand lines: machine fills (n3 190800 bvs) and a jackpot (c2102 11421.11 win 3), when there is exactly one.</summary>
    public static (List<PadRow> Fills, PadJack? Jack) Parse(string text)
    {
        var fills = new List<PadRow>();
        var jacks = new List<PadJack>();
        foreach (var raw in text.Replace("\r", "").Split('\n'))
        {
            var line = raw.Trim();
            if (line == "")
                continue;
            Match m;
            if (Regex.IsMatch(line, @"^(n|nrt|a|atm)\s*(\d)\s+\$?\d", I))
            {
                foreach (var part in SplitFills(line))
                {
                    m = Regex.Match(part, @"^(n|nrt|a|atm)\s*(\d)\s+\$?(\d[\d,]*(?:\.\d+)?)(k?)(?![A-Za-z0-9_.])\s*(.*)$", I);
                    if (!m.Success)
                        continue;
                    bool nrt = char.ToLowerInvariant(m.Groups[1].Value[0]) == 'n';
                    int d = int.Parse(m.Groups[2].Value);
                    if (d >= 1 && d <= (nrt ? 4 : 5))
                        fills.Add(new PadRow(Machine: (nrt ? "NRT" : "ATM") + d, Amount: PadMoney(m.Groups[3].Value, m.Groups[4].Value), Note: Forms.PadNote(m.Groups[5].Value)));
                }
            }
            else if ((m = Regex.Match(line, @"^([A-Za-z]\d{3,5})\s+\$?(\d[\d,]*(?:\.\d+)?)(k?)\s+w(?:in(?:dow)?)?\.?\s*#?(\d+)\b", I)).Success)
                jacks.Add(new PadJack(m.Groups[1].Value.ToUpperInvariant(), Forms.Under10k(PadMoney(m.Groups[2].Value, m.Groups[3].Value)), m.Groups[4].Value));
        }
        return (fills, jacks.Count == 1 ? jacks[0] : null);
    }

    /// <summary>
    /// What the pad text can fill: a machine, a table, an amount, an alert #
    /// (only when the pad holds exactly one of that kind), machine fills and
    /// a jackpot line.
    /// </summary>
    public static PadHints Hints(string text, IReadOnlyList<string>? tables)
    {
        var h = new PadHints();
        if (text.Trim() == "")
            return h;
        var found = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match m in Regex.Matches(text, @"(?<![A-Za-z0-9])((?:[A-Za-z]\d{3,5})|(?:NRT|ATM)\d)(?![A-Za-z0-9])", I))
            found.Add(m.Groups[1].Value.ToUpperInvariant());
        if (found.Count == 1)
            h.Machine = found.First();
        found.Clear();
        if (tables is not null)
            foreach (var it in tables)
                if (Regex.IsMatch(text, @"(?<![A-Za-z0-9])" + it + @"(?![A-Za-z0-9])", I))
                    found.Add(it);
        if (found.Count == 1)
            h.Table = found.First();
        found.Clear();
        foreach (Match m in Regex.Matches(text, @"(?<![A-Za-z0-9_.])\$\s?(\d[\d,]*(?:\.\d+)?)(k?)(?![A-Za-z0-9_])"))
            found.Add(PadMoney(m.Groups[1].Value, m.Groups[2].Value));
        foreach (Match m in Regex.Matches(text, @"(?<![A-Za-z0-9_.$,])(\d[\d,]*(?:\.\d+)?)\s?(k)(?![A-Za-z0-9_])", I))
            found.Add(PadMoney(m.Groups[1].Value, m.Groups[2].Value));
        if (found.Count == 1)
            h.Money = found.First();
        found.Clear();
        foreach (Match m in Regex.Matches(text, @"(?<!\d)\d{8}(?!\d)"))
            found.Add(m.Value);
        if (found.Count == 1)
            h.Alert = found.First();
        var (fills, jack) = Parse(text);
        h.Fills = fills;
        h.Jack = jack;
        return h;
    }

    /// <summary>"open 202 closing 204": the tables to open and to close, when both kinds are there.</summary>
    public static bool OpenClose(IReadOnlyList<string> rest, string code, IReadOnlyList<string>? tables, out List<string> opened, out List<string> closed)
    {
        opened = new();
        closed = new();
        var cur = code == "auto" ? "closed" : "opened";
        bool sawOpen = cur == "opened", sawClose = cur == "closed";
        foreach (var w in rest)
        {
            var lw = w.ToLowerInvariant();
            if (lw is "open" or "opening" or "opened")
            {
                cur = "opened"; sawOpen = true;
                continue;
            }
            if (lw is "auto" or "close" or "closing" or "closed")
            {
                cur = "closed"; sawClose = true;
                continue;
            }
            var t = PadTable(w, tables);
            if (t == "")
                return false;
            (cur == "opened" ? opened : closed).Add(t);
        }
        return sawOpen && sawClose && opened.Count > 0 && closed.Count > 0;
    }

    /// <summary>
    /// A shorthand line that starts with a code word (fill 205 5.5, open 201
    /// 202, jack c2102 11421.11 w3 cash, bv c2102 4471 full, account 123456,
    /// n3 190800 bvs, or any code word followed by words for its boxes).
    /// null when the first line isn't one.
    /// </summary>
    public static PadShortcutResult? Shortcut(string text, IReadOnlyCollection<string> triggers, IReadOnlyDictionary<string, IReadOnlyList<string>> lists)
    {
        var line = text.Replace("\r", "").Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l != "") ?? "";
        if (line == "")
            return null;
        var words = Regex.Replace(line, @"\s+", " ").Split(' ').ToList();
        var code = words[0].ToLowerInvariant();
        var rest = new List<string>();
        var srcText = text;
        lists.TryGetValue("tables", out var tables);
        var alias = DailyLogFills.ListMapGet(lists, "alias", code);
        if (alias != "")
            code = alias.Trim().TrimStart(';').ToLowerInvariant();
        if (code == "opening")
            code = "open";
        var known = new HashSet<string> { "fill", "open", "auto", "jack", "bv", "account", "mfill", "opening" };
        var sh = Parse(text);
        if (known.Contains(code))
        {
            rest.AddRange(words.Skip(1));
            if (code == "mfill")
                srcText = Regex.Replace(text, @"^\s*\S+\s*", "");
        }
        else if (words.Count > 1 && words[^1].Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            code = "auto";
            rest.AddRange(words.Take(words.Count - 1));
        }
        else if (sh.Fills.Count > 0)
            code = "mfill";
        else if (sh.Jack is not null)
        {
            code = "jack";
            rest.AddRange(words);
        }
        else
        {
            var trig = triggers.FirstOrDefault(t => t.Equals(";" + code, StringComparison.OrdinalIgnoreCase));
            if (trig is null)
                return null;
            if (words.Count == 1)
                return new PadShortcutResult(trig, null);
            return new PadShortcutResult(trig, new PadHints { Words = words.Skip(1).ToList(), Generic = true });
        }
        var trigger = ";" + code;
        var h = new PadHints();
        if (code == "fill")
        {
            bool ok = rest.Count >= 2 && rest.Count % 2 == 0;
            for (int i = 0; i + 1 < rest.Count; i += 2)
            {
                var t = PadTable(rest[i], tables);
                var a = PadAmount(rest[i + 1], true);
                if (t == "" || a == "")
                    ok = false;
                else
                    h.Rows.Add(new PadRow(Table: t, Amount: a));
            }
            h.Go = ok && h.Rows.Count > 0;
        }
        else if ((code == "open" || code == "auto") && OpenClose(rest, code, tables, out var opened, out var closed))
        {
            trigger = ";oc";
            h.Opened = opened;
            h.Closed = closed;
            h.Go = true;
        }
        else if (code == "open" || code == "auto")
        {
            bool ok = rest.Count > 0;
            foreach (var w in rest)
            {
                var t = PadTable(w, tables);
                if (t == "")
                    ok = false;
                else
                    h.Rows.Add(new PadRow(Table: t));
            }
            h.Go = ok && h.Rows.Count > 0;
        }
        else if (code == "jack")
        {
            string machine = "", amount = "", window = "", time = "", paid = "";
            bool afterWin = false;
            for (int k = 0; k < rest.Count; k++)
            {
                var w = rest[k];
                Match m;
                if (machine == "" && Regex.IsMatch(w, @"^[A-Za-z]\d{3,5}$"))
                    machine = w.ToUpperInvariant();
                else if (window == "" && (m = Regex.Match(w, @"^w(?:in(?:dow)?)?\.?#?(\d*)$", I)).Success)
                {
                    Match m2;
                    if (m.Groups[1].Value != "")
                        window = m.Groups[1].Value;
                    else if (k < rest.Count - 1 && (m2 = Regex.Match(rest[k + 1], @"^#?(\d+)$")).Success)
                    {
                        window = m2.Groups[1].Value;
                        k++;
                    }
                    afterWin = true;
                }
                else if (afterWin && time == "" && Regex.IsMatch(w, @"^(\d{4}|\d{1,2}:\d\d)$"))
                    time = w;
                else if (paid == "" && Regex.IsMatch(w, @"^(cash|cheque|check|chq)$", I))
                    paid = w.Equals("cash", StringComparison.OrdinalIgnoreCase) ? "all cash" : "by cheque";
                else if (amount == "" && Regex.IsMatch(w, @"^\$?[\d,]+(?:\.\d+)?k?$"))
                    amount = Forms.Under10k(PadAmount(w));
            }
            if (machine != "" && amount != "" && window != "")
            {
                h.Jack = new PadJack(machine, amount, window);
                h.Machine = machine;
                if (time != "")
                    h.Time = time;
                if (paid != "")
                    h.Paid = paid;
                h.Expect = 3 + (time != "" ? 1 : 0) + (paid != "" ? 1 : 0);
                h.Go = true;
            }
        }
        else if (code == "bv")
        {
            foreach (var w in rest)
            {
                if (h.Machine is null && Regex.IsMatch(w, @"^[A-Za-z]\d{3,5}$"))
                    h.Machine = w.ToUpperInvariant();
                else if (h.Asset is null && Regex.IsMatch(w, @"^\d{3,}$"))
                    h.Asset = w;
                else if (h.Reason is null && Regex.IsMatch(w, "^f", I))
                    h.Reason = "Full";
                else if (h.Reason is null && Regex.IsMatch(w, "^d", I))
                    h.Reason = "Defective";
            }
            h.Expect = 3;
            h.Go = h.Machine != null && h.Asset != null && h.Reason != null;
        }
        else if (code == "mfill")
        {
            var fills = Parse(srcText).Fills;
            if (fills.Count > 0)
            {
                h.Fills = fills;
                h.Go = true;
            }
        }
        else if (code == "account")
        {
            if (rest.Count > 0 && Regex.IsMatch(rest[0], @"^\d{3,}$"))
            {
                h.Account = rest[0];
                h.Expect = 1;
                h.Go = true;
            }
        }
        return new PadShortcutResult(trigger, h);
    }

    /// <summary>Which list item a pad word picks (from 1): exact, a number ending an item, a start, a word start, or a position. 0 = none.</summary>
    public static int MatchItem(IReadOnlyList<string> items, string w)
    {
        var lw = w.ToLowerInvariant();
        for (int j = 0; j < items.Count; j++)
            if (items[j].ToLowerInvariant() == lw)
                return j + 1;
        List<int> hits;
        if (Regex.IsMatch(w, @"^\d+$"))
        {
            hits = Enumerable.Range(0, items.Count).Where(j => Regex.IsMatch(items[j], @"^\D*" + w + "$")).ToList();
            if (hits.Count == 1)
                return hits[0] + 1;
        }
        hits = Enumerable.Range(0, items.Count).Where(j => items[j].ToLowerInvariant().StartsWith(lw, StringComparison.Ordinal)).ToList();
        if (hits.Count == 1)
            return hits[0] + 1;
        if (hits.Count > 1)
            return 0;
        for (int j = 0; j < items.Count; j++)
            foreach (var part in items[j].Split(' '))
                if (part != "" && part.ToLowerInvariant().StartsWith(lw, StringComparison.Ordinal) && !hits.Contains(j))
                    hits.Add(j);
        if (hits.Count == 1)
            return hits[0] + 1;
        if (hits.Count == 0 && Regex.IsMatch(w, @"^\d+$") && int.TryParse(w, out var n) && n >= 1 && n <= items.Count)
            return n;
        return 0;
    }
}

/// <summary>The call pad's text and the earlier calls this shift, kept on this PC so a crash can't lose a call.</summary>
public sealed class PadCall
{
    public string Start { get; set; } = "";
    public long Keys { get; set; }
    public string Text { get; set; } = "";
}

public static class CallPadFiles
{
    /// <summary>Reads the pad and earlier calls; files older than 14 hours (an earlier shift) are thrown away.</summary>
    public static (PadCall Current, List<PadCall> History, DateTime? Written) Load(string padFile, string histFile, DateTime now)
    {
        foreach (var f in new[] { padFile, histFile })
            if (File.Exists(f) && Forms.HoursBetween(File.GetLastWriteTime(f), now) >= 14)
                try { File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        var cur = new PadCall();
        DateTime? written = null;
        if (File.Exists(padFile))
        {
            var t = IniFile.ReadText(padFile).Replace("\r\n", "\n");
            int nl = t.IndexOf('\n');
            var head = (nl >= 0 ? t[..nl] : "").Split('|');
            cur.Start = head.Length > 0 ? head[0] : "";
            cur.Keys = head.Length > 1 && long.TryParse(head[1], out var k) ? k : 0;
            cur.Text = nl >= 0 ? t[(nl + 1)..] : t;
            written = File.GetLastWriteTime(padFile);
        }
        var hist = new List<PadCall>();
        if (File.Exists(histFile))
        {
            foreach (var chunk in IniFile.ReadText(histFile).Replace("\r\n", "\n").Split("@@@@ "))
            {
                if (chunk.Trim() == "")
                    continue;
                int nl = chunk.IndexOf('\n');
                if (nl < 0)
                    continue;
                var head = chunk[..nl].Split('|');
                hist.Add(new PadCall
                {
                    Start = head[0],
                    Keys = head.Length > 1 && long.TryParse(head[1], out var k) ? k : 0,
                    Text = chunk[(nl + 1)..].TrimEnd('\r', '\n'),
                });
            }
        }
        return (cur, hist, written);
    }

    public static void Save(string padFile, string histFile, PadCall cur, IReadOnlyList<PadCall> history)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(padFile)!);
        if (cur.Text.Trim() == "")
        {
            if (File.Exists(padFile))
                File.Delete(padFile);
        }
        else
            File.WriteAllText(padFile, cur.Start + "|" + cur.Keys + "\n" + cur.Text, new UTF8Encoding(true));
        if (history.Count == 0)
        {
            if (File.Exists(histFile))
                File.Delete(histFile);
        }
        else
        {
            var sb = new StringBuilder();
            foreach (var h in history)
                sb.Append("@@@@ ").Append(h.Start).Append('|').Append(h.Keys).Append('\n').Append(h.Text.Replace("@@@@", "@@@")).Append('\n');
            File.WriteAllText(histFile, sb.ToString(), new UTF8Encoding(true));
        }
    }
}
