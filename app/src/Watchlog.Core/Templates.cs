using System.Text.RegularExpressions;

namespace Watchlog.Core;

/// <summary>A box on a form: {Name: option | option}.</summary>
public sealed record TemplateBox(string Name, IReadOnlyList<string> Options)
{
    /// <summary>Choices in the box's list (options that aren't settings like now, money, blank=...).</summary>
    public IReadOnlyList<string> Choices => Options.Where(o => !TemplateParser.IsSetting(o)).ToList();

    /// <summary>Settings such as now, money, clip, blank=XX, if A=B.</summary>
    public IReadOnlyList<string> Settings => Options.Where(TemplateParser.IsSetting).ToList();
}

/// <summary>One code word line:  ;trigger (Name) = wording >> Location | Topic | Reference</summary>
public sealed record Template(
    string Trigger,
    string Name,
    string Wording,
    IReadOnlyList<string> DailyLog,
    bool Repeat,
    IReadOnlyList<TemplateBox> Boxes,
    string Group,
    string Source,
    int Line)
{
    public string Title => Name != "" ? Name : Trigger;
    public bool IsForm => Boxes.Count > 0;
    public bool FillsDailyLog => DailyLog.Count >= 3;
}

/// <summary>One full-entry daily log:  +Name = Location | Topic | Reference | Synopsis [| end]</summary>
public sealed record FullLog(string Name, string Location, string Topic, string Reference, string Synopsis, bool ClickEnd, string Source, int Line);

/// <summary>A shared list:  @name = A | B | short=Long</summary>
public sealed record TemplateList(string Name, IReadOnlyList<string> Items, string Source, int Line);

public sealed class TemplateSet
{
    public List<Template> Templates { get; } = new();
    public List<FullLog> FullLogs { get; } = new();
    public List<TemplateList> Lists { get; } = new();
    public List<string> Problems { get; } = new();
    public string WordingVersion { get; set; } = "";
    public string ProgramVersion { get; set; } = "";
    public string MainFile { get; set; } = "";
}

/// <summary>
/// Reads templates.txt (and my-templates.txt) the way the AutoHotkey
/// Watchlog does (LoadTemplates / AddTemplates / ReadEntries / ReadLists),
/// so the new app shows exactly the same code words.
/// </summary>
public static partial class TemplateParser
{
    [GeneratedRegex(@"^(\S+)\s*\((.*)\)$")]
    private static partial Regex TriggerName();

    [GeneratedRegex(@"\{([^{}]+)\}")]
    private static partial Regex Box();

    [GeneratedRegex(@"(?i)\s*\{repeat\}")]
    private static partial Regex RepeatRx();

    [GeneratedRegex(@"^#\s*-{3,}\s*(.+?)\s*-*\s*$")]
    private static partial Regex GroupRx();

    [GeneratedRegex(@"(?i)^#\s*Wording version:\s*(.+)$")]
    private static partial Regex WordingRx();

    [GeneratedRegex(@"(?i)^#\s*Program version:\s*(.+)$")]
    private static partial Regex ProgramRx();

    private static readonly string[] SettingWords =
    {
        "now", "time", "money", "percent", "clip", "last", "saved", "next", "pick", "upper", "caps", "tidy",
        "thousands", "under10k", "several", "openfirst", "closedfirst", "auto", "alertcopy", "matchcopy", "fromcopy",
    };

    /// <summary>True for a box option that changes how the box works rather than being a choice.</summary>
    public static bool IsSetting(string option)
    {
        var o = option.Trim();
        var lower = o.ToLowerInvariant();
        if (SettingWords.Contains(lower))
            return true;
        if (lower.StartsWith('@'))
            return true;
        foreach (var start in new[] { "now+", "blank=", "prefix=", "suffix=", "numberprefix=", "if ", "only ", "after ", "recall " })
        {
            if (lower.StartsWith(start, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    /// <summary>Splits on | that are not inside {boxes} (Watchlog's SplitTop).</summary>
    public static List<string> SplitTop(string s)
    {
        var parts = new List<string>();
        int depth = 0, start = 0;
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '{')
                depth++;
            else if (s[i] == '}')
                depth = Math.Max(0, depth - 1);
            else if (s[i] == '|' && depth == 0)
            {
                parts.Add(s[start..i].Trim());
                start = i + 1;
            }
        }
        parts.Add(s[start..].Trim());
        return parts;
    }

    public static List<TemplateBox> Boxes(string text)
    {
        var boxes = new List<TemplateBox>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match m in Box().Matches(text))
        {
            var inner = m.Groups[1].Value;
            if (inner.Equals("repeat", StringComparison.OrdinalIgnoreCase))
                continue;
            int colon = inner.IndexOf(':');
            var name = (colon >= 0 ? inner[..colon] : inner).Trim();
            if (name.EndsWith('?'))
                name = name[..^1];
            var options = colon >= 0
                ? inner[(colon + 1)..].Split('|').Select(o => o.Trim()).Where(o => o != "").ToList()
                : new List<string>();
            if (name != "" && seen.Add(name))
                boxes.Add(new TemplateBox(name, options));
        }
        return boxes;
    }

    /// <summary>Reads one file's text into <paramref name="set"/>.</summary>
    public static void Read(string content, string source, TemplateSet set)
    {
        var group = "";
        var triggers = new HashSet<string>(set.Templates.Select(t => t.Trigger), StringComparer.Ordinal);
        var lines = content.Replace("\r\n", "\n").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            int lineNo = i + 1;
            var line = lines[i].Trim();
            if (line == "")
                continue;
            if (line[0] == '#')
            {
                Match gm;
                if ((gm = GroupRx().Match(line)).Success)
                    group = Tidy(gm.Groups[1].Value);
                else if ((gm = WordingRx().Match(line)).Success && set.WordingVersion == "")
                    set.WordingVersion = gm.Groups[1].Value.Trim();
                else if ((gm = ProgramRx().Match(line)).Success && set.ProgramVersion == "")
                    set.ProgramVersion = gm.Groups[1].Value.Trim();
                continue;
            }
            int eq = line.IndexOf('=');
            if (eq < 0)
            {
                set.Problems.Add($"{source} line {lineNo}: missing the = sign");
                continue;
            }
            var left = line[..eq].Trim();
            var right = line[(eq + 1)..].Trim();
            if (line[0] == '@')
            {
                set.Lists.Add(new TemplateList(left[1..].Trim(), right.Split('|').Select(x => x.Trim()).Where(x => x != "").ToList(), source, lineNo));
                continue;
            }
            if (line[0] == '+')
            {
                var p = SplitTop(right);
                if (p.Count < 4)
                {
                    set.Problems.Add($"{source} line {lineNo}: a full daily log needs  Location | Topic | Reference | Synopsis");
                    continue;
                }
                bool end = p.Count >= 5 && p[^1].Equals("end", StringComparison.OrdinalIgnoreCase);
                var synopsis = string.Join(" | ", p.Skip(3).Take(p.Count - 3 - (end ? 1 : 0)));
                set.FullLogs.Add(new FullLog(left[1..].Trim(), p[0], p[1], p[2], synopsis, end, source, lineNo));
                continue;
            }

            var trig = left;
            var name = "";
            var tm = TriggerName().Match(left);
            if (tm.Success)
            {
                trig = tm.Groups[1].Value;
                name = tm.Groups[2].Value.Trim();
            }
            if (trig == "" || trig.Contains(' '))
            {
                set.Problems.Add($"{source} line {lineNo}: the trigger can't have spaces in it");
                continue;
            }
            if (!triggers.Add(trig))
            {
                set.Problems.Add($"{source} line {lineNo}: {trig} is in the templates twice, so this line was skipped");
                continue;
            }

            var text = right.Replace("\\n", "\n");
            bool repeat = RepeatRx().IsMatch(text);
            text = RepeatRx().Replace(text, "");
            var daily = new List<string>();
            int at = text.LastIndexOf(" >> ", StringComparison.Ordinal);
            if (at >= 0)
            {
                var tail = SplitTop(text[(at + 4)..]);
                if (tail.Count >= 3)
                    daily = tail;
                else
                    set.Problems.Add($"{source} line {lineNo}: {trig} has >> but needs three parts after it:  >> Location | Topic | Reference");
                text = text[..at].TrimEnd();
            }
            set.Templates.Add(new Template(trig, name, text, daily, repeat, Boxes(text + " " + string.Join(" | ", daily)), group, source, lineNo));
        }
    }

    private static string Tidy(string s)
    {
        s = s.Trim();
        if (s.Length == 0)
            return s;
        // "FORMS" -> "Forms", "START / END OF SHIFT (asks ...)" -> "Start / end of shift (asks ...)"
        return s.ToUpperInvariant() == s ? char.ToUpperInvariant(s[0]) + s[1..].ToLowerInvariant() : s;
    }

    /// <summary>Loads the templates the way Watchlog picks them: the team file when
    /// [Templates] Shared= is set and readable, else templates.txt; then my-templates.txt.</summary>
    public static TemplateSet Load(WatchlogPaths paths, IniFile settings)
    {
        var set = new TemplateSet();
        var shared = settings.Get("Templates", "Shared", "").Trim(' ', '\t', '"');
        var main = paths.Templates;
        if (shared != "" && File.Exists(shared))
            main = shared;
        set.MainFile = main;
        var mainText = TryRead(main);
        if (mainText is null)
            set.Problems.Add("Can't find templates.txt in " + Path.GetDirectoryName(main));
        else
            Read(mainText, Path.GetFileName(main), set);
        var mine = Path.Combine(paths.Home, "my-templates.txt");
        var mineText = TryRead(mine);
        if (mineText is not null)
            Read(mineText, "my-templates.txt", set);
        return set;
    }

    private static string? TryRead(string path)
    {
        try
        {
            return File.Exists(path) ? IniFile.ReadText(path) : null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
