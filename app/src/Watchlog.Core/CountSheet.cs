using System.Globalization;
using System.Text.RegularExpressions;

namespace Watchlog.Core;

/// <summary>One line on the count sheet: p pending, d done, s skipped.</summary>
public sealed class CountLine
{
    public string State = "p";
    public string Time = "";
    public string Text = "";
}

/// <summary>
/// The soft count checklist (Watchlog v3.39.0): the day's lines from the
/// @count-tables / @count-slots / @count-tablesbuy lists (or built in),
/// kept in count sheet.ini ([Sheet] Started, N, First; [Lines] n=state|time|text).
/// </summary>
public sealed class CountSheet
{
    public List<CountLine> Lines = new();
    public string Started = "";

    public static IReadOnlyList<string> Wording(string kind, IReadOnlyDictionary<string, IReadOnlyList<string>> lists)
    {
        if (lists.TryGetValue("count-" + kind, out var l) && l.Count > 0)
            return l;
        if (kind == "tables")
            return new[]
            {
                "Count Team entered Count Room for Soft Count start.", "Tables Soft Count started.",
                "[date]; $___. Starting Pod [first] Soft Count.", "Pod [first] Total; $___. Calling Main Banker for Partial Buy.",
                "Main Banker entered for Partial Buy.", "Partial complete, totals confirmed. Count Team on break.",
                "Count Team back from break. Pod [second] Soft Count started.", "Pod [second] Total; $___. Calling Main Banker for Buy.",
                "Main Banker entered for Buy.", "Buy complete, totals confirmed. Calling Security for Sweep.",
                "Security Officer entered Count Room for Sweep.", "Sweep complete.",
            };
        if (kind == "slots")
            return new[]
            {
                "Count Team entered Count Room for Soft Count start. Pod [first] Soft Count started.",
                "Pod [first] complete. Count Team on break.", "Count Team back from break. Pod [second] Soft Count started.",
                "Pod 1 and 2 Total; $___. Calling Main Banker for Buy.", "Main Banker entered for Buy.",
                "Buy complete, totals confirmed. Calling Security for Sweep.", "Security Officer entered Count Room for Sweep.", "Sweep complete.",
            };
        return new[] { "Calling Main Banker for Tables Buy.", "Main Banker entered for Tables Buy.", "Tables Buy complete, totals confirmed." };
    }

    public static string Ordinal(int n)
    {
        if (n % 100 is >= 11 and <= 13)
            return n + "th";
        int last = n % 10;
        return n + (last == 1 ? "st" : last == 2 ? "nd" : last == 3 ? "rd" : "th");
    }

    public static string FillIn(string text, int firstPod, DateTime now) =>
        text.Replace("[first]", firstPod.ToString()).Replace("[second]", firstPod == 1 ? "2" : "1")
            .Replace("[date]", now.ToString("MMM", CultureInfo.InvariantCulture) + ", " + Ordinal(now.Day)).Replace("|", "/");

    /// <summary>70385 -> 70,385; 1144.005k -> 1,144,005; 1.2m -> 1,200,000.</summary>
    public static string Money(string typed)
    {
        var clean = typed.Trim().Replace("$", "").Replace(",", "").Replace(" ", "").ToLowerInvariant();
        var m = Regex.Match(clean, @"^(\d+(?:\.\d+)?|\.\d+)(k|m)?$");
        if (!m.Success)
            return typed.Trim();
        var amt = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        if (m.Groups[2].Value == "k") amt *= 1000;
        else if (m.Groups[2].Value == "m") amt *= 1000000;
        return Forms.FixMoney(Math.Abs(amt - Math.Round(amt)) < 0.005 ? ((long)Math.Round(amt)).ToString(CultureInfo.InvariantCulture) : amt.ToString("0.00", CultureInfo.InvariantCulture));
    }

    public void Begin(bool tables, int firstPod, IReadOnlyDictionary<string, IReadOnlyList<string>> lists, DateTime now)
    {
        Lines = Wording(tables ? "tables" : "slots", lists).Select(t => new CountLine { Text = FillIn(t, firstPod, now) }).ToList();
        Started = Forms.Stamp(now);
    }

    /// <summary>The first line still to do (0-based), or -1 when finished.</summary>
    public int Next() => Lines.FindIndex(l => l.State == "p");

    public int LastDone() => Lines.FindLastIndex(l => l.State == "d");

    /// <summary>Stamps line i (filled = its text with the amount), moving it up behind the last done one. Returns "HH:mm - text".</summary>
    public string Stamp(int i, string filled, DateTime now)
    {
        var ln = Lines[i];
        ln.Text = filled;
        ln.Time = now.ToString("HH:mm", CultureInfo.InvariantCulture);
        ln.State = "d";
        Lines.RemoveAt(i);
        Lines.Insert(LastDone() + 1, ln);
        return ln.Time + " - " + ln.Text;
    }

    /// <summary>Inserts lines as the next ones; returns where the first went.</summary>
    public int AddNext(IEnumerable<string> texts)
    {
        int pos = Next();
        if (pos < 0)
            pos = Lines.Count;
        int i = pos;
        foreach (var t in texts)
            Lines.Insert(i++, new CountLine { Text = t.Replace("|", "/") });
        return pos;
    }

    public string LogText() => string.Join("\r\n", Lines.Where(l => l.State == "d").Select(l => l.Time + " - " + l.Text));

    public static CountSheet Load(IIniStore ini, string file, DateTime now)
    {
        var s = new CountSheet { Started = ini.Read(file, "Sheet", "Started", "") };
        int.TryParse(ini.Read(file, "Sheet", "N", "0"), out var n);
        for (int i = 1; i <= n; i++)
        {
            var parts = ini.Read(file, "Lines", i.ToString(), "").Split('|', 3);
            if (parts.Length == 3 && parts[2] != "")
                s.Lines.Add(new CountLine { State = parts[0], Time = parts[1], Text = parts[2] });
        }
        if (Forms.FromStamp(s.Started) is { } st && Forms.HoursBetween(st, now) >= 14)
            return new CountSheet();
        return s;
    }

    public void Save(IIniStore ini, string file)
    {
        ini.DeleteSection(file, "Lines");
        ini.Write(file, "Sheet", "Started", Started);
        ini.Write(file, "Sheet", "N", Lines.Count.ToString());
        for (int i = 0; i < Lines.Count; i++)
            ini.Write(file, "Lines", (i + 1).ToString(), Lines[i].State + "|" + Lines[i].Time + "|" + Lines[i].Text);
    }
}
