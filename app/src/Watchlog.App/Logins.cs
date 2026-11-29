using System.Runtime.InteropServices;

namespace Watchlog.App;

/// <summary>
/// Logins (DoLogin in Watchlog): types the username, Tab, the password from
/// Windows Credential Manager on this PC ("Watchlog: user", the same entry
/// your Watchlog saved), Enter. Never into Notepad, mail, chat, Office,
/// Watchlog's own windows or the daily log unless the login names its program.
/// </summary>
internal static class Logins
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct CREDENTIAL
    {
        public uint Flags, Type;
        public IntPtr TargetName, Comment;
        public long LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public uint Persist, AttributeCount;
        public IntPtr Attributes, TargetAlias, UserName;
    }
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool CredReadW(string target, uint type, uint flags, out IntPtr cred);
    [DllImport("advapi32.dll")] private static extern void CredFree(IntPtr cred);

    private static string Read(string target)
    {
        if (!CredReadW(target, 1, 0, out var p) || p == IntPtr.Zero)
            return "";
        try
        {
            var c = Marshal.PtrToStructure<CREDENTIAL>(p);
            return c.CredentialBlobSize > 0 && c.CredentialBlob != IntPtr.Zero
                ? Marshal.PtrToStringUni(c.CredentialBlob, (int)c.CredentialBlobSize / 2) : "";
        }
        finally { CredFree(p); }
    }

    public static string Password(string user)
    {
        var pw = Read("Watchlog: " + user);
        return pw != "" ? pw : Read("Log Templates: " + user);
    }

    /// <summary>The window that must never get a typed password, or "".</summary>
    private static string Blocked(IntPtr h)
    {
        var exe = Hands.ExeOf(h).ToLowerInvariant();
        if (exe == (System.Diagnostics.Process.GetCurrentProcess().ProcessName + ".exe").ToLowerInvariant())
            return "a Watchlog window";
        if (System.Text.RegularExpressions.Regex.IsMatch(exe, "^(notepad|outlook|olk|ms-teams|teams|winword|excel|onenote|slack|whatsapp|discord)\\.exe$"))
            return exe;
        if (Hands.TitleOf(h).Contains("Daily Log Entry"))
            return "the daily log";
        return "";
    }

    /// <summary>Window= can name several windows, separated by |.</summary>
    private static bool WindowOk(string win, IntPtr fore) =>
        win.Split('|').Select(p => p.Trim()).Where(p => p != "").Any(p => Hands.Windows(p).Contains(fore));

    /// <summary>Runs on the hands thread, after the typed code word was taken back out.</summary>
    public static void Type(string trig, string user, string win, string settingsPw)
    {
        var fore = Native.GetForegroundWindow();
        if (win != "" && !WindowOk(win, fore))
        {
            Hands.Activity("Login " + trig + " NOT typed: the window it is locked to wasn't in front");
            Toast.Show("Login not typed: the program it's for isn't in front.", 3500);
            return;
        }
        if (win == "" && Blocked(fore) is { Length: > 0 } b)
        {
            Hands.Activity("Login " + trig + " NOT typed: " + b + " was in front");
            Toast.Show("Login not typed: " + b + " is in front. Click the program it's for first.", 4000);
            return;
        }
        var pw = Password(user);
        if (pw == "")
            pw = settingsPw;
        if (pw == "")
        {
            Toast.Show("There's no password saved on this PC for " + user + ". Click Give code words back and type " + trig + " once, so your Watchlog asks for it and saves it.", 6000);
            return;
        }
        Native.WaitForModifiersUp();
        Native.TypeText(user);
        Native.PressKey(0x09);
        Native.TypeText(pw);
        Native.PressKey(0x0D);
        Runner.Count("login", user.Length + pw.Length + 2 - trig.Length, "Login " + trig);
        pw = "";
        Hands.Activity("Login typed: " + trig + " (" + user + ") into " + Hands.ExeOf(fore));
    }
}
