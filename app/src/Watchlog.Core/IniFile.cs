using System.Text;

namespace Watchlog.Core;

/// <summary>
/// Reads the .ini files the AutoHotkey Watchlog writes (settings.ini,
/// time saved.ini and the rest). Read only: the new app never changes them
/// in Stage 1. Works like Windows' own ini reading: section and key names
/// ignore upper/lower case, and the first copy of a key wins.
/// </summary>
public sealed class IniFile
{
    private readonly Dictionary<string, List<KeyValuePair<string, string>>> _sections =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Loads a file. A missing or locked file gives an empty one.</summary>
    public static IniFile Load(string path)
    {
        try
        {
            return File.Exists(path) ? Parse(ReadText(path)) : new IniFile();
        }
        catch (IOException)
        {
            return new IniFile();
        }
        catch (UnauthorizedAccessException)
        {
            return new IniFile();
        }
    }

    public static IniFile Parse(string text)
    {
        var ini = new IniFile();
        List<KeyValuePair<string, string>>? current = null;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed[0] == ';')
                continue;
            if (trimmed[0] == '[' && trimmed.EndsWith(']'))
            {
                var name = trimmed[1..^1].Trim();
                if (!ini._sections.TryGetValue(name, out current))
                {
                    current = new List<KeyValuePair<string, string>>();
                    ini._sections[name] = current;
                }
                continue;
            }
            if (current is null)
                continue;
            int eq = line.IndexOf('=');
            if (eq <= 0)
                continue;
            current.Add(new KeyValuePair<string, string>(line[..eq].Trim(), line[(eq + 1)..].Trim()));
        }
        return ini;
    }

    /// <summary>A key's value, or <paramref name="fallback"/> when it isn't there.</summary>
    public string Get(string section, string key, string fallback = "")
    {
        if (_sections.TryGetValue(section, out var lines))
        {
            foreach (var kv in lines)
            {
                if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase))
                    return kv.Value;
            }
        }
        return fallback;
    }

    /// <summary>Every key=value line of a section, in file order.</summary>
    public IReadOnlyList<KeyValuePair<string, string>> Section(string section) =>
        _sections.TryGetValue(section, out var lines) ? lines : Array.Empty<KeyValuePair<string, string>>();

    public bool HasSection(string section) => _sections.ContainsKey(section);

    /// <summary>
    /// Reads a file while Watchlog may be writing it (shared read), and
    /// works out its text encoding: UTF-16 or UTF-8 with a marker, plain
    /// UTF-8, or the old Windows "ANSI" one.
    /// </summary>
    public static string ReadText(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var ms = new MemoryStream();
        fs.CopyTo(ms);
        return Decode(ms.ToArray());
    }

    public static string Decode(byte[] bytes)
    {
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        try
        {
            return new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(bytes);
        }
    }
}
