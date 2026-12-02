using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Watchlog.Core;

/// <summary>A code word as the editor sees it (the parts of its line, split up for editing).</summary>
public sealed class EditableTemplate
{
    public int Line { get; set; }
    public string Trigger { get; set; } = ";";
    public string Name { get; set; } = "";
    /// <summary>The wording with real new lines (\n in the file).</summary>
    public string Wording { get; set; } = "";
    public bool Repeat { get; set; }
    public bool FillsDailyLog { get; set; }
    public string Location { get; set; } = "";
    public string Topic { get; set; } = "";
    public string Reference { get; set; } = "";
    /// <summary>What comes after Reference: end, new, and anything else, kept as it was.</summary>
    public List<string> After { get; set; } = new();
    public string Section { get; set; } = "";

    public bool ClickEnd
    {
        get => After.Any(a => a.Equals("end", StringComparison.OrdinalIgnoreCase));
        set => SetAfter("end", value);
    }

    public bool AlwaysNew
    {
        get => After.Any(a => a.Equals("new", StringComparison.OrdinalIgnoreCase));
        set => SetAfter("new", value);
    }

    private void SetAfter(string word, bool on)
    {
        After.RemoveAll(a => a.Equals(word, StringComparison.OrdinalIgnoreCase));
        if (!on)
            return;
        // end comes before new, the way templates.txt writes them
        if (word == "end")
            After.Insert(0, "end");
        else
            After.Add(word);
    }

    public EditableTemplate Copy() => new()
    {
        Line = Line, Trigger = Trigger, Name = Name, Wording = Wording, Repeat = Repeat, FillsDailyLog = FillsDailyLog,
        Location = Location, Topic = Topic, Reference = Reference, After = After.ToList(), Section = Section,
    };

    /// <summary>The line as it goes in the file:  ;trig (Name) = wording >> Location | Topic | Reference {repeat}</summary>
    public string ToLine()
    {
        var sb = new StringBuilder();
        sb.Append(Trigger.Trim());
        if (Name.Trim() != "")
            sb.Append(" (").Append(Name.Trim()).Append(')');
        sb.Append(" = ");
        var wording = Wording.Replace("\r\n", "\n").Replace("\r", "\n").Trim(' ', '\t').Replace("\n", "\\n");
        sb.Append(wording);
        if (FillsDailyLog)
        {
            var parts = new List<string> { Location.Trim(), Topic.Trim(), Reference.Trim() };
            parts.AddRange(After.Select(a => a.Trim()).Where(a => a != ""));
            sb.Append(" >> ").Append(string.Join(" | ", parts).Trim());
        }
        if (Repeat)
            sb.Append(" {repeat}");
        return sb.ToString();
    }
}

public sealed class EditableList
{
    public int Line { get; set; }
    public string Name { get; set; } = "";
    public List<string> Items { get; set; } = new();
    public string ToLine() => "@" + Name.Trim() + " = " + string.Join(" | ", Items.Select(i => i.Trim()).Where(i => i != ""));
}

public sealed class EditableFullLog
{
    public int Line { get; set; }
    public string Name { get; set; } = "";
    public string Location { get; set; } = "";
    public string Topic { get; set; } = "";
    public string Reference { get; set; } = "";
    public string Synopsis { get; set; } = "";
    public bool ClickEnd { get; set; }

    public string ToLine() =>
        "+" + Name.Trim() + " = " + (string.Join(" | ", Location.Trim(), Topic.Trim(), Reference.Trim(), Synopsis.Trim().Replace("\r\n", " ").Replace("\n", " "))
        + (ClickEnd ? " | end" : "")).Trim();
}

/// <summary>
/// A templates file opened for editing, the same way Watchlog's own template
/// editor does it (EdRead / EdScan / EdWrite in Watchlog.ahk): the file is
/// kept as lines, only the lines you change are rewritten, notes and headings
/// stay exactly as they were, the wording version line is bumped, and a copy
/// of the old file goes to %LOCALAPPDATA%\Watchlog\template backups (last 20)
/// before anything is written.
/// </summary>
public sealed partial class TemplateDocument
{
    [GeneratedRegex(@"^(\S+)\s*\((.*)\)$")]
    private static partial Regex TriggerName();

    [GeneratedRegex(@"(?i)\s*\{repeat\}")]
    private static partial Regex RepeatRx();

    [GeneratedRegex(@"^#\s*-{3,}\s*(.+?)\s*-*\s*$")]
    private static partial Regex HeadingRx();

    [GeneratedRegex(@"(?i)^(#\s*Wording version\s*:\s*)(.*?)\s*$")]
    private static partial Regex WordingRx();

    [GeneratedRegex(@"^(.*?)\s*\((\d+)\)$")]
    private static partial Regex VersionCount();

    public string File { get; }
    public List<string> Lines { get; }
    public bool Crlf { get; }
    public bool Bom { get; }
    public DateTime LoadedWriteTime { get; private set; }

    public List<EditableTemplate> Templates { get; } = new();
    public List<EditableList> Lists { get; } = new();
    public List<EditableFullLog> FullLogs { get; } = new();
    /// <summary>Section headings and the line they're on (0-based).</summary>
    public List<(string Name, int Line)> Sections { get; } = new();

    private TemplateDocument(string file, string text, bool bom, DateTime time)
    {
        File = file;
        Bom = bom;
        Crlf = text.Contains("\r\n");
        Lines = text.Replace("\r\n", "\n").Split('\n').ToList();
        LoadedWriteTime = time;
        Scan();
    }

    public static TemplateDocument Open(string file)
    {
        byte[] bytes = System.IO.File.Exists(file) ? System.IO.File.ReadAllBytes(file) : Array.Empty<byte>();
        bool bom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
        var time = System.IO.File.Exists(file) ? System.IO.File.GetLastWriteTimeUtc(file) : DateTime.MinValue;
        return new TemplateDocument(file, IniFile.Decode(bytes), bom, time);
    }

    /// <summary>For tests: a document from text, not tied to a real file.</summary>
    public static TemplateDocument FromText(string text, string file = "templates.txt") =>
        new(file, text, false, DateTime.MinValue);

    /// <summary>"START / END OF SHIFT (asks which bay)" -> "Start / end of shift" (Watchlog's EdSectionName).</summary>
    public static string SectionName(string s)
    {
        s = Regex.Replace(s, @"\s*\(.*$", "").Trim();
        return s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..].ToLowerInvariant();
    }

    public void Scan()
    {
        Templates.Clear();
        Lists.Clear();
        FullLogs.Clear();
        Sections.Clear();
        var section = "";
        for (int i = 0; i < Lines.Count; i++)
        {
            var line = Lines[i].Trim();
            if (line == "")
                continue;
            if (line[0] == '#')
            {
                var h = HeadingRx().Match(line);
                if (h.Success)
                {
                    section = SectionName(h.Groups[1].Value);
                    Sections.Add((section, i));
                }
                continue;
            }
            int eq = line.IndexOf('=');
            if (eq < 0)
                continue;
            var left = line[..eq].Trim();
            var body = line[(eq + 1)..].Trim();
            if (line[0] == '@')
            {
                Lists.Add(new EditableList { Line = i, Name = left[1..].Trim(), Items = body.Split('|').Select(x => x.Trim()).Where(x => x != "").ToList() });
                continue;
            }
            if (line[0] == '+')
            {
                var p = TemplateParser.SplitTop(body);
                bool end = p.Count >= 5 && p[^1].Equals("end", StringComparison.OrdinalIgnoreCase);
                FullLogs.Add(new EditableFullLog
                {
                    Line = i,
                    Name = left[1..].Trim(),
                    Location = p.ElementAtOrDefault(0) ?? "",
                    Topic = p.ElementAtOrDefault(1) ?? "",
                    Reference = p.ElementAtOrDefault(2) ?? "",
                    Synopsis = string.Join(" | ", p.Skip(3).Take(Math.Max(0, p.Count - 3 - (end ? 1 : 0)))),
                    ClickEnd = end,
                });
                continue;
            }
            Templates.Add(ParseTemplate(i, left, body, section));
        }
    }

    private static EditableTemplate ParseTemplate(int line, string left, string body, string section)
    {
        var t = new EditableTemplate { Line = line, Section = section, Trigger = left };
        var m = TriggerName().Match(left);
        if (m.Success)
        {
            t.Trigger = m.Groups[1].Value;
            t.Name = m.Groups[2].Value.Trim();
        }
        t.Repeat = RepeatRx().IsMatch(body);
        body = RepeatRx().Replace(body, "");
        int at = body.LastIndexOf(" >> ", StringComparison.Ordinal);
        if (at >= 0)
        {
            var parts = TemplateParser.SplitTop(body[(at + 4)..]);
            t.FillsDailyLog = true;
            t.Location = parts.ElementAtOrDefault(0) ?? "";
            t.Topic = parts.ElementAtOrDefault(1) ?? "";
            t.Reference = parts.ElementAtOrDefault(2) ?? "";
            t.After = parts.Skip(3).Where(x => x != "").ToList();
            body = body[..at];
        }
        t.Wording = body.TrimEnd(' ', '\t').Replace("\\n", "\n");
        return t;
    }

    /// <summary>Puts a changed code word back on its line (or adds it at the end of its section when Line is -1).</summary>
    public void Save(EditableTemplate t)
    {
        var line = t.ToLine();
        if (t.Line >= 0 && t.Line < Lines.Count)
            Lines[t.Line] = line;
        else
            Lines.Insert(InsertAt(t.Section), line);
        Scan();
    }

    public void Save(EditableList l)
    {
        if (l.Line >= 0 && l.Line < Lines.Count)
            Lines[l.Line] = l.ToLine();
        else
        {
            // after the last list, or before the first template
            int at = Lists.Count > 0 ? Lists[^1].Line + 1 : Templates.Count > 0 ? Templates[0].Line : Lines.Count;
            Lines.Insert(at, l.ToLine());
        }
        Scan();
    }

    public void Save(EditableFullLog f)
    {
        if (f.Line >= 0 && f.Line < Lines.Count)
            Lines[f.Line] = f.ToLine();
        else
        {
            int at = FullLogs.Count > 0 ? FullLogs[^1].Line + 1 : Lines.Count;
            Lines.Insert(at, f.ToLine());
        }
        Scan();
    }

    /// <summary>Removes a template, list or full log line.</summary>
    public void DeleteLine(int line)
    {
        if (line >= 0 && line < Lines.Count)
        {
            Lines.RemoveAt(line);
            Scan();
        }
    }

    /// <summary>Where a new code word goes: after the last one in its section, else under the heading, else at the end.</summary>
    public int InsertAt(string section)
    {
        var inSection = Templates.Where(x => x.Section == section).ToList();
        if (inSection.Count > 0)
            return inSection[^1].Line + 1;
        var head = Sections.FirstOrDefault(s => s.Name == section);
        if (head.Name is not null)
            return head.Line + 1;
        return Lines.Count;
    }

    /// <summary>"# Wording version: Nov 28, 2026 (5)" -> today's date, (6) if it's still the same day, else (1).</summary>
    public string BumpVersion(DateTime now)
    {
        var today = now.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
        for (int i = 0; i < Lines.Count; i++)
        {
            var m = WordingRx().Match(Lines[i]);
            if (!m.Success)
                continue;
            var v = VersionCount().Match(m.Groups[2].Value);
            int n = v.Success && v.Groups[1].Value == today ? int.Parse(v.Groups[2].Value, CultureInfo.InvariantCulture) + 1 : 1;
            var version = $"{today} ({n})";
            Lines[i] = m.Groups[1].Value + version;
            return version;
        }
        return "";
    }

    public string Text => string.Join(Crlf ? "\r\n" : "\n", Lines);

    /// <summary>True when someone (Watchlog's own editor, Notepad, OneDrive) changed the file after it was opened here.</summary>
    public bool ChangedOnDisk() =>
        System.IO.File.Exists(File) && System.IO.File.GetLastWriteTimeUtc(File) != LoadedWriteTime;

    /// <summary>Backs up the file as it is, bumps the wording version and writes. Returns the backup's path.</summary>
    public string Write(string backupFolder, DateTime now)
    {
        string backup = "";
        if (System.IO.File.Exists(File))
        {
            Directory.CreateDirectory(backupFolder);
            backup = Path.Combine(backupFolder, Path.GetFileNameWithoutExtension(File) + " " + now.ToString("yyyy-MM-dd HHmmss", CultureInfo.InvariantCulture) + ".txt");
            System.IO.File.Copy(File, backup, true);
            // keep the last 20, the same as Watchlog
            var old = new DirectoryInfo(backupFolder).GetFiles("*.txt").OrderByDescending(f => f.LastWriteTimeUtc).Skip(20);
            foreach (var f in old)
            {
                try { f.Delete(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
        BumpVersion(now);
        var encoding = new UTF8Encoding(Bom);
        var tmp = File + ".saving";
        System.IO.File.WriteAllText(tmp, Text, encoding);
        System.IO.File.Move(tmp, File, true);
        LoadedWriteTime = System.IO.File.GetLastWriteTimeUtc(File);
        Scan();
        return backup;
    }

    // ---- Checks (Watchlog's EdProblems) -----------------------------------

    /// <summary>What's wrong with a code word, in plain words. Empty when it's fine.</summary>
    public List<string> Problems(EditableTemplate t, IEnumerable<string> otherFileTriggers, IEnumerable<string> loginTriggers, IEnumerable<string> otherLists)
    {
        var p = new List<string>();
        var trig = t.Trigger.Trim();
        if (trig == "" || trig == ";")
            p.Add("Type a shortcut, like ;jack");
        else if (Regex.IsMatch(trig, @"[\s=(){}|]"))
            p.Add("The shortcut can't have spaces or = ( ) { } | in it.");
        else
        {
            if (trig[0] != ';')
                p.Add("Start the shortcut with ; so it never fires while you're typing normally.");
            if (Regex.IsMatch(trig, "(?i)^(;t|;dd|;dt)"))
                p.Add($"{trig} starts like a time or date stamp (;t ;dd ;dt), so it would never fire.");
            foreach (var o in Templates.Where(x => x.Line != t.Line && x.Trigger != ""))
            {
                if (o.Trigger == trig)
                    p.Add($"{trig} is already used in this file.");
                else if (o.Trigger.StartsWith(trig, StringComparison.Ordinal) || trig.StartsWith(o.Trigger, StringComparison.Ordinal))
                    p.Add($"{trig} and {o.Trigger} start the same way, so the shorter one fires before you finish typing the longer one.");
            }
            foreach (var o in otherFileTriggers)
            {
                if (o.StartsWith(trig, StringComparison.Ordinal) || trig.StartsWith(o, StringComparison.Ordinal))
                    p.Add(o == trig ? $"{trig} is already a code word in your other templates file." : $"{trig} and {o} start the same way ({o} is in your other templates file).");
            }
            foreach (var o in loginTriggers.Where(x => x != ""))
            {
                if (o.StartsWith(trig, StringComparison.Ordinal) || trig.StartsWith(o, StringComparison.Ordinal))
                    p.Add($"{trig} clashes with the login shortcut {o}.");
            }
        }
        if (Regex.IsMatch(t.Name, "[=()]"))
            p.Add("The name can't have = ( or ) in it.");
        if (t.Wording.Trim() == "")
            p.Add("The wording is empty.");
        var all = t.Wording + (t.FillsDailyLog ? " " + t.Location + " " + t.Topic + " " + t.Reference : "");
        int depth = 0;
        bool bad = false;
        foreach (var c in all)
        {
            if (c == '{') { depth++; bad |= depth > 1; }
            else if (c == '}') { depth--; bad |= depth < 0; }
        }
        if (bad || depth != 0)
            p.Add("A { has no matching } (or the other way round).");
        if (t.FillsDailyLog && new[] { t.Location, t.Topic, t.Reference }.Any(f => TemplateParser.SplitTop(f).Count > 1))
            p.Add("Location, Topic and Reference can't have | in them (outside a box).");
        if (all.Contains(" >> ", StringComparison.Ordinal) && !t.FillsDailyLog)
            p.Add("The wording has >> in it. Use the daily log boxes below instead.");
        var lists = new HashSet<string>(Lists.Select(l => l.Name).Concat(otherLists), StringComparer.OrdinalIgnoreCase);
        foreach (Match m in Regex.Matches(all, @"\{([^{}]*)\}"))
        {
            var inner = m.Groups[1].Value;
            int colon = inner.IndexOf(':');
            var name = (colon >= 0 ? inner[..colon] : inner).Trim();
            if (name == "")
                p.Add("A box has no name: " + m.Value);
            if (colon >= 0)
            {
                foreach (var opt in inner[(colon + 1)..].Split('|').Select(o => o.Trim()))
                {
                    if (opt.StartsWith('@') && !lists.Contains(opt[1..]))
                        p.Add($"There's no shared list called {opt}.");
                }
            }
        }
        return p.Distinct().ToList();
    }
}
