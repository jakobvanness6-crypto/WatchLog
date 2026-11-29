using System.Text.RegularExpressions;

namespace Watchlog.Core;

/// <summary>One log in the shift journal: time, title, keystrokes saved (if noted) and the text.</summary>
public sealed record JournalEntry(string Time, string Title, long? Keys, string Body);

/// <summary>One shift in a journal file (a file can hold more than one).</summary>
public sealed record JournalShift(string File, string Started, string Pc, string? EndedAt, IReadOnlyList<JournalEntry> Entries)
{
    public bool Ended => EndedAt is not null;
}

/// <summary>
/// Reads Documents\Shift Journal\yyyy-MM-dd.txt the way the AutoHotkey
/// Watchlog writes it (see Journal() in Watchlog.ahk):
///   === Shift started Sat Nov 28, 2026  21:42  (PCNAME) ===
///   21:45  Jackpot  [k112]
///          the log text, indented 7 spaces
///   === Shift ended 05:58 ===
/// Lines it doesn't recognise (edited by hand) are kept as text, never dropped.
/// </summary>
public static partial class Journal
{
    [GeneratedRegex(@"^=== Shift started (.+?)\s+\((.*?)\) ===\s*$")]
    private static partial Regex StartRx();

    [GeneratedRegex(@"^=== Shift ended (\d\d:\d\d) ===")]
    private static partial Regex EndRx();

    [GeneratedRegex(@"^(\d\d:\d\d)  (.*?)(?:  \[k(\d+)\])?\s*$")]
    private static partial Regex EntryRx();

    [GeneratedRegex(@"^\d{4}-\d\d-\d\d$")]
    private static partial Regex DayNameRx();

    public static List<JournalShift> Parse(string text, string file)
    {
        var shifts = new List<JournalShift>();
        string? started = null, pc = null, ended = null;
        var entries = new List<JournalEntry>();
        string? time = null, title = null;
        long? keys = null;
        var body = new List<string>();
        bool any = false;

        void EndEntry()
        {
            if (title is not null)
                entries.Add(new JournalEntry(time ?? "", title, keys, string.Join("\n", body).Trim()));
            time = title = null;
            keys = null;
            body.Clear();
        }

        void EndShift()
        {
            EndEntry();
            if (any || entries.Count > 0)
                shifts.Add(new JournalShift(file, started ?? Path.GetFileNameWithoutExtension(file), pc ?? "", ended, entries.ToList()));
            entries.Clear();
            started = pc = ended = null;
            any = false;
        }

        foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            Match m;
            if ((m = StartRx().Match(line)).Success)
            {
                EndShift();
                started = m.Groups[1].Value.Trim();
                pc = m.Groups[2].Value.Trim();
                any = true;
                continue;
            }
            if ((m = EndRx().Match(line)).Success)
            {
                EndEntry();
                ended = m.Groups[1].Value;
                any = true;
                continue;
            }
            if ((m = EntryRx().Match(line)).Success)
            {
                EndEntry();
                time = m.Groups[1].Value;
                title = m.Groups[2].Value.Trim();
                keys = m.Groups[3].Success && long.TryParse(m.Groups[3].Value, out var k) ? k : null;
                continue;
            }
            if (line.Trim().Length == 0)
            {
                if (title is not null && body.Count > 0)
                    body.Add("");
                continue;
            }
            if (title is null)
            {
                // text with no log line above it: keep it as its own entry
                time = "";
                title = line.Trim();
                continue;
            }
            body.Add(line.StartsWith("       ", StringComparison.Ordinal) ? line[7..] : line.Trim());
        }
        EndShift();
        return shifts;
    }

    /// <summary>Journal files (yyyy-MM-dd.txt) in the given folders, newest day first.
    /// When both folders have the same day, the one changed last is used.</summary>
    public static List<string> FindFiles(IEnumerable<string> folders, int max = 90)
    {
        var byDay = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var dir in folders)
        {
            try
            {
                if (!Directory.Exists(dir))
                    continue;
                foreach (var f in Directory.EnumerateFiles(dir, "*.txt"))
                {
                    var name = Path.GetFileNameWithoutExtension(f);
                    if (!DayNameRx().IsMatch(name))
                        continue;
                    if (!byDay.TryGetValue(name, out var had) || File.GetLastWriteTime(f) > File.GetLastWriteTime(had))
                        byDay[name] = f;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return byDay.OrderByDescending(kv => kv.Key, StringComparer.Ordinal).Take(max).Select(kv => kv.Value).ToList();
    }

    public static List<JournalShift> Load(string file)
    {
        try
        {
            return Parse(IniFile.ReadText(file), file);
        }
        catch (IOException)
        {
            return new List<JournalShift>();
        }
        catch (UnauthorizedAccessException)
        {
            return new List<JournalShift>();
        }
    }
}
