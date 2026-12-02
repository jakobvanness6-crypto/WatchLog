using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// The casino autocorrect (autocorrect.txt, "what you type = what it becomes"):
/// in the app's own boxes (forms, call pad) and in every program (Watchlog
/// v3.33.0: the fix is typed, never put on the clipboard). Only words that
/// expand by 3 letters or more count in time saved, and only the letters added.
/// </summary>
internal static class Autocorrect
{
    private static Dictionary<string, string> _map = new(StringComparer.OrdinalIgnoreCase);
    private static DateTime _stamp = DateTime.MinValue;
    private static long _checked;
    public static string File => Path.Combine(Hands.Data.Paths.Home, "autocorrect.txt");
    private static string LastUsed => Path.Combine(Hands.Data.Paths.Data, "last used.ini");

    private const string Default = "abm = ABM\nagco = AGCO\najm = AJM\napc = APC\nccom = CCOM\ncvt = CVT\ncfe = CFE\ncpu = CPU\nxvu = XVU\nctr = CTR\neprom = EPROM\ngms = GMS\ngbhc = GBHC\nioc = IOC\nolg = OLG\nptm = PTM\npmgr = PMGR\nromsig = ROMSIG\ntito = TITO\nmeal = MEAL\nram = RAM\nwan = WAN\ngm = GM\nhandpay = hand pay\ncashbox = cash box\nsoftcount = soft count\nmainbank = Main Bank\nshortpay = short pay\nshredit = Shred-it\nshreddit = Shred-it\n";

    /// <summary>[CallPad] Autocorrect (on unless no/off/0/false).</summary>
    public static bool Enabled() => !Regex.IsMatch(Hands.Data.Cfg("CallPad", "Autocorrect", "yes").Trim().ToLowerInvariant(), "^(no|off|0|false)$");

    /// <summary>Every program, this PC: last used.ini [Autocorrect] Everywhere (default per [Modules] AutoEverywhere).</summary>
    public static bool EverywhereOn()
    {
        var v = WinIniStore.Instance.Read(LastUsed, "Autocorrect", "Everywhere", "").Trim();
        return v != "" ? v != "0" : Runner.ModuleDefault("AutoEverywhere");
    }

    public static void SetEverywhere(bool on) => WinIniStore.Instance.Write(LastUsed, "Autocorrect", "Everywhere", on ? "1" : "0");

    public static Dictionary<string, string> Parse(string text)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line == "" || line.StartsWith('#'))
                continue;
            int eq = line.IndexOf('=');
            if (eq < 0)
                continue;
            var wrong = line[..eq].Trim();
            var right = line[(eq + 1)..].Trim();
            if (wrong != "" && right != "" && !wrong.Contains(' '))
                map[wrong] = right;
        }
        return map;
    }

    /// <summary>The list, read again when autocorrect.txt changes (checked at most once a second).</summary>
    public static Dictionary<string, string> Map()
    {
        if (Environment.TickCount64 - _checked < 1000)
            return _map;
        _checked = Environment.TickCount64;
        if (!Enabled())
            return _map = new(StringComparer.OrdinalIgnoreCase);
        var stamp = System.IO.File.Exists(File) ? System.IO.File.GetLastWriteTime(File) : DateTime.MinValue.AddDays(1);
        if (stamp == _stamp && _map.Count > 0)
            return _map;
        _stamp = stamp;
        string text = Default;
        try { if (System.IO.File.Exists(File)) text = System.IO.File.ReadAllText(File); } catch (IOException) { }
        _map = Parse(text);
        return _map;
    }

    /// <summary>The fix for a word, or null. Plurals (titos -> TITOs) and a leading capital carry over.</summary>
    public static string? Fix(string word, IReadOnlyDictionary<string, string> map)
    {
        string? rep = null;
        if (map.TryGetValue(word, out var r))
            rep = r;
        else if (word.Length >= 3 && (word.EndsWith('s') || word.EndsWith('S')) && map.TryGetValue(word[..^1], out var r2))
            rep = r2 + "s";
        if (rep is null || rep == word)
            return null;
        if (char.IsUpper(word[0]) && char.IsLower(rep[0]))
            rep = char.ToUpper(rep[0]) + rep[1..];
        return rep;
    }

    /// <summary>AutoHotkey's hotstring case: typed in all caps = all caps; first letter capital = first letter capital.</summary>
    public static string HotstringCase(string typed, string rep)
    {
        if (typed.Length > 1 && typed.All(c => !char.IsLetter(c) || char.IsUpper(c)) && typed.Any(char.IsLetter))
            return rep.ToUpperInvariant();
        if (char.IsUpper(typed[0]) && rep.Length > 0)
            return char.ToUpper(rep[0]) + rep[1..];
        return rep;
    }

    public static int Gain(string typed, string rep) => rep.Length - typed.Length >= 3 ? rep.Length - typed.Length : 0;

    public static void Count(string typed, string rep)
    {
        int g = Gain(typed, rep);
        if (g > 0)
            Runner.Count("auto", g, "Autocorrect: " + typed.ToLowerInvariant());
    }

    /// <summary>Fixes the word just finished in one of the app's own boxes (Ctrl+Z puts it back).</summary>
    public static void Attach(TextBox box)
    {
        bool busy = false;
        box.TextChanged += (_, _) =>
        {
            if (busy)
                return;
            var map = Map();
            if (map.Count == 0)
                return;
            int caret = box.CaretIndex;
            var text = box.Text;
            if (caret < 2 || caret > text.Length)
                return;
            char ch = text[caret - 1];
            if (!" \t\n\r.,;:!?)".Contains(ch))
                return;
            int wordEnd = caret - 1;
            if (ch == '\n' && wordEnd > 0 && text[wordEnd - 1] == '\r')
                wordEnd--;
            var m = Regex.Match(text[..wordEnd], @"([\p{L}\d'-]+)$");
            if (!m.Success)
                return;
            var word = m.Groups[1].Value;
            if (Fix(word, map) is not { } rep)
                return;
            int start = wordEnd - word.Length;
            busy = true;
            try
            {
                box.Select(start, word.Length);
                box.SelectedText = rep;
                box.CaretIndex = caret + rep.Length - word.Length;
            }
            finally { busy = false; }
            Count(word, rep);
        };
    }

    public static void Attach(ComboBox cb)
    {
        cb.Loaded += (_, _) =>
        {
            if (cb.Template.FindName("PART_EditableTextBox", cb) is TextBox tb)
                Attach(tb);
        };
    }
}
