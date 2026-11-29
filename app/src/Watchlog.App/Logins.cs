using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Watchlog.Core;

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

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct CREDENTIALW
    {
        public uint Flags, Type;
        public string TargetName, Comment;
        public long LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public uint Persist, AttributeCount;
        public IntPtr Attributes;
        public string TargetAlias, UserName;
    }
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CredWriteW")]
    private static extern bool CredWrite(ref CREDENTIALW cred, uint flags);

    /// <summary>Saves a password as "Watchlog: user" in Windows Credential Manager (this PC only).</summary>
    public static bool Save(string user, string pw)
    {
        var blob = Marshal.StringToCoTaskMemUni(pw);
        try
        {
            var c = new CREDENTIALW
            {
                Type = 1, TargetName = "Watchlog: " + user, CredentialBlobSize = (uint)(pw.Length * 2),
                CredentialBlob = blob, Persist = 2, UserName = user,
            };
            return CredWrite(ref c, 0);
        }
        finally { Marshal.FreeCoTaskMem(blob); }
    }

    /// <summary>Asks once (masked) for a password the PC doesn't have yet and saves it in Credential Manager.</summary>
    private static string AskPassword(string trig, string user)
    {
        string result = "";
        var done = new ManualResetEventSlim();
        Application.Current.Dispatcher.Invoke(() =>
        {
            var w = new Window
            {
                Title = "Watchlog - " + trig, SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterScreen, Topmost = true,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI"),
            };
            w.SetResourceReference(Window.BackgroundProperty, "Surface");
            var p = new StackPanel { Margin = new Thickness(20), Width = 380 };
            p.Children.Add(Ui.Text("There's no password saved on this PC for " + user + ".\n\nType it once. It's kept in Windows Credential Manager on this PC, not in settings.ini.", 13.5));
            var box = new PasswordBox { FontSize = 14, Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(0, 12, 0, 12) };
            p.Children.Add(box);
            var ok = Ui.MakeButton("OK", (_, _) => { result = box.Password; w.Close(); }, on: true);
            ok.IsDefault = true;
            ok.HorizontalAlignment = HorizontalAlignment.Right;
            p.Children.Add(ok);
            w.Content = p;
            w.Loaded += (_, _) => box.Focus();
            w.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) w.Close(); };
            w.ShowDialog();
            done.Set();
        });
        return result;
    }

    // ---- reminders ("log in again" after Remind= minutes) and SDS bookkeeping, in the same registry values as Watchlog ----
    private const string RegPath = @"Software\Watchlog";
    private static readonly Dictionary<string, System.Threading.Timer> Timers = new();

    private static string? RegGet(string name) => Registry.CurrentUser.OpenSubKey(RegPath)?.GetValue(name) as string;
    private static void RegPut(string name, string val)
    {
        using var k = Registry.CurrentUser.CreateSubKey(RegPath);
        k.SetValue(name, val, RegistryValueKind.String);
    }
    private static void RegDel(string name) => Registry.CurrentUser.OpenSubKey(RegPath, true)?.DeleteValue(name, false);

    public static bool IsSdsLogin(string user) => Registry.CurrentUser.OpenSubKey(RegPath)?.GetValue("SdsLogin " + user) is int v && v == 1;

    private static bool IsSdsWindow(string win, string user) => win.Contains("SDS", StringComparison.Ordinal) || IsSdsLogin(user);

    private static void StartReminder(string trig, string user, int minutes)
    {
        if (minutes <= 0)
            return;
        CloseReminder();
        RegPut("LastLogin " + user, Forms.Stamp(DateTime.Now));
        Arm(trig, user, minutes, minutes * 60);
    }

    private static void Arm(string trig, string user, int minutes, int secs)
    {
        lock (Timers)
        {
            if (Timers.TryGetValue(user, out var old))
                old.Dispose();
            Timers[user] = new System.Threading.Timer(_ => Application.Current.Dispatcher.BeginInvoke(() => ShowReminder(trig, user, minutes)), null, Math.Max(secs, 1) * 1000L, Timeout.Infinite);
        }
    }

    /// <summary>After a restart: picks the countdown back up from the last login.</summary>
    public static void ResumeReminders(IEnumerable<(string Trig, string User, int Remind)> logins)
    {
        foreach (var (trig, user, remind) in logins)
        {
            if (remind <= 0 || Forms.FromStamp(RegGet("LastLogin " + user) ?? "") is not { } last)
                continue;
            int left = remind * 60 - (int)(DateTime.Now - last).TotalSeconds;
            if (left > 0)
                Arm(trig, user, remind, left);
            else if (left > -600)
                Arm(trig, user, remind, 1);
        }
    }

    private static Window? _reminder;

    private static void CloseReminder()
    {
        Application.Current.Dispatcher.Invoke(() => { _reminder?.Close(); _reminder = null; });
    }

    private static void ShowReminder(string trig, string user, int minutes)
    {
        // SDS signs itself back in, so its "log in again" warning isn't needed
        if (Hands.Data.Cfg("SDS", "ResignMinutes", "62").Trim() != "0" && IsSdsLogin(user))
            return;
        _reminder?.Close();
        var w = new Window
        {
            Title = "Login reminder", SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize,
            WindowStyle = WindowStyle.ToolWindow, Topmost = true, ShowActivated = false, ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.Manual,
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI"),
        };
        w.SetResourceReference(Window.BackgroundProperty, "Surface");
        var p = new StackPanel { Margin = new Thickness(16, 12, 16, 12) };
        p.Children.Add(Ui.Text("Time to log in again  (" + minutes + " minutes since the last one)", 14, FontWeights.SemiBold));
        p.Children.Add(Ui.Text(trig + "      " + user, 14));
        ((TextBlock)p.Children[^1]).Margin = new Thickness(0, 8, 0, 10);
        var ok = Ui.MakeButton("OK", (_, _) => w.Close(), on: true);
        ok.HorizontalAlignment = HorizontalAlignment.Left;
        p.Children.Add(ok);
        w.Content = p;
        w.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) w.Close(); };
        w.Closed += (_, _) => { if (_reminder == w) _reminder = null; };
        var wa = SystemParameters.WorkArea;
        w.Left = wa.Right - 380;
        w.Top = wa.Bottom - 150;
        w.Show();
        w.Left = wa.Right - w.ActualWidth - 12;
        w.Top = wa.Bottom - w.ActualHeight - 12;
        _reminder = w;
        if (Hands.Data.Cfg("Reminder", "Beep", "no").Trim().ToLowerInvariant() is "yes" or "on" or "1" or "true")
            Console.Beep(750, 250);
    }

    public sealed record Login(string Trig, string User, string Win, string Pw, int Remind);

    /// <summary>The saved logins: [User] LoginTrigger/LoginUser, then [Login1] to [Login9].</summary>
    public static List<Login> All()
    {
        var ini = WinIniStore.Instance;
        var f = Hands.Data.Paths.Settings;
        var list = new List<Login>();
        var lu = ini.Read(f, "User", "LoginUser", "").Trim();
        var lt = ini.Read(f, "User", "LoginTrigger", "").Trim();
        if (lu != "" && lt != "")
            list.Add(new Login(lt, lu, "", ini.Read(f, "User", "LoginPassword", ""), 0));
        for (int i = 1; i <= 9; i++)
        {
            var u = ini.Read(f, "Login" + i, "User", "").Trim();
            var tr = ini.Read(f, "Login" + i, "Trigger", "").Trim();
            if (u == "" || tr == "")
                continue;
            list.Add(new Login(tr, u, ini.Read(f, "Login" + i, "Window", "").Trim(), ini.Read(f, "Login" + i, "Password", ""),
                int.TryParse(ini.Read(f, "Login" + i, "Remind", "").Trim(), out var rm) ? rm : 0));
        }
        return list;
    }

    /// <summary>The saved login locked to the program in front (Window= in settings.ini), or null.</summary>
    public static Login? ForFront()
    {
        var fore = Native.GetForegroundWindow();
        return All().FirstOrDefault(l => l.Win != "" && l.Trig.StartsWith(';') && WindowOk(l.Win, fore));
    }

    /// <summary>True when a password is saved on this PC for the username.</summary>
    public static bool HasPassword(string user) => Password(user) != "";

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool CredDeleteW(string target, uint type, uint flags);

    /// <summary>Deletes the password saved on this PC for the username (CredRemove).</summary>
    public static bool Remove(string user) => CredDeleteW("Watchlog: " + user, 1, 0);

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
    internal static bool WindowOk(string win, IntPtr fore) =>
        win.Split('|').Select(p => p.Trim()).Where(p => p != "").Any(p => Hands.Windows(p).Contains(fore));

    /// <summary>Runs on the hands thread, after the typed code word was taken back out.</summary>
    public static void Type(string trig, string user, string win, string settingsPw, int remind = 0)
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
            pw = AskPassword(trig, user);
            if (pw == "")
                return;
            if (Save(user, pw))
                Hands.Activity("Password saved on this PC for " + user + " (asked at first use)");
            else
                Toast.Box("Couldn't save the password in Credential Manager, so it will ask again next time.", "Watchlog");
            if (fore != IntPtr.Zero)
                Hands.Activate(fore, 1000);
            fore = Native.GetForegroundWindow();
        }
        Native.WaitForModifiersUp();
        Native.TypeText(user);
        Native.PressKey(0x09);
        Native.TypeText(pw);
        Native.PressKey(0x0D);
        Runner.Count("login", user.Length + pw.Length + 2 - trig.Length, "Login " + trig);
        pw = "";
        bool sds = Hands.TitleOf(fore).StartsWith("SDS", StringComparison.OrdinalIgnoreCase);
        if (sds)
        {
            try { Registry.CurrentUser.CreateSubKey(RegPath).SetValue("SdsLogin " + user, 1, RegistryValueKind.DWord); } catch (Exception) { }
        }
        if (sds && Hands.Data.Cfg("SDS", "ResignMinutes", "62").Trim() != "0")
            Sds.StartResign();
        if (!(sds && Hands.Data.Cfg("SDS", "ResignMinutes", "62").Trim() != "0"))
            StartReminder(trig, user, remind);
        else
        {
            RegDel("LastLogin " + user);
            lock (Timers) { if (Timers.TryGetValue(user, out var t)) t.Dispose(); }
        }
        Hands.Activity("Login typed: " + trig + " (" + user + ") into " + Hands.ExeOf(fore));
    }
}
