using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// Facial rec copies (NoteCopy in Watchlog): the facial rec page won't copy
/// the alert # and the match % together, so the last copy of each is kept
/// in memory only (never written to disk), forgotten after 10 minutes
/// ([Forms] FaceCopyMinutes) or once used. An alert # is an 8-digit number
/// (or the number after "Alert" in a longer copy), a match is a percentage;
/// one copy that has both fills both (Forms.FaceCopies). Only copies made in
/// the browser (Edge, or Chrome with [Paths] Browser=chrome) count, so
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

    /// <summary>How long a copy is kept (4.1.0: 10 minutes, was 2), in ms.</summary>
    private static long KeepMs()
    {
        var mins = int.TryParse(Hands.Data.Cfg("Forms", "FaceCopyMinutes", "10").Trim(), out var n) && n > 0 ? n : 10;
        return mins * 60000L;
    }

    /// <summary>Called when the clipboard changes (on the window's thread).</summary>
    public static void ClipboardChanged()
    {
        var fore = Native.GetForegroundWindow();
        if (!Hands.ExeOf(fore).Equals(BrowserExe(), StringComparison.OrdinalIgnoreCase))
            return;
        var (alert, match) = Forms.FaceCopies(Hands.ClipText());
        lock (Gate)
        {
            if (alert != "")
                Memory["alert"] = (alert, Environment.TickCount64);
            if (match != "")
                Memory["match"] = (match, Environment.TickCount64);
        }
    }

    public static string Recent(string kind)
    {
        long keep = KeepMs();
        lock (Gate)
            return Memory.TryGetValue(kind, out var m) && Environment.TickCount64 - m.At < keep ? m.Text : "";
    }

    public static void Forget(string kind)
    {
        lock (Gate)
            Memory.Remove(kind);
    }
}
