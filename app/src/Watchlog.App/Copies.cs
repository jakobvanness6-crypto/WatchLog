using System.Text.RegularExpressions;

namespace Watchlog.App;

/// <summary>
/// Facial rec copies (NoteCopy in Watchlog): the facial rec page won't copy
/// the alert # and the match % together, so the last copy of each is kept
/// in memory only (never written to disk), forgotten after 2 minutes or
/// once used. Only an 8-digit number or a percentage, and only when copied
/// in the browser (Edge, or Chrome with [Paths] Browser=chrome), so
/// Citrix's clipboard is never read.
/// </summary>
internal static class Copies
{
    private static readonly Dictionary<string, (string Text, long At)> Memory = new();
    private static readonly object Gate = new();

    public static string BrowserExe()
    {
        var b = Hands.Data.Cfg("Paths", "Browser", "edge").Trim().ToLowerInvariant();
        return b is "chrome" or "google chrome" ? "chrome.exe" : "msedge.exe";
    }

    /// <summary>Called when the clipboard changes (on the window's thread).</summary>
    public static void ClipboardChanged()
    {
        var fore = Native.GetForegroundWindow();
        if (!Hands.ExeOf(fore).Equals(BrowserExe(), StringComparison.OrdinalIgnoreCase))
            return;
        var text = Hands.ClipText().Trim();
        lock (Gate)
        {
            if (Regex.IsMatch(text, @"^\d{8}$"))
                Memory["alert"] = (text, Environment.TickCount64);
            else if (Regex.IsMatch(text, @"^\d{1,3}(\.\d+)?\s*%$"))
                Memory["match"] = (Regex.Replace(text, @"\s*%$", ""), Environment.TickCount64);
        }
    }

    public static string Recent(string kind)
    {
        lock (Gate)
            return Memory.TryGetValue(kind, out var m) && Environment.TickCount64 - m.At < 120000 ? m.Text : "";
    }

    public static void Forget(string kind)
    {
        lock (Gate)
            Memory.Remove(kind);
    }
}
