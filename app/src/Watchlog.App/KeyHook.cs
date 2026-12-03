using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// Typed code words (Watchlog's hotstrings, :*C:): watches what you type in
/// every program and, the moment a code word is complete, takes the typed
/// letters back out and runs it. Only on when you switch it on (Take over
/// typed code words). Then your Watchlog's own code word prefix is parked
/// (settings.ini [Triggers] Prefix=;;;) so it stays quiet. Stamps, logins
/// and the Audit window fill are done here too. Closing the new app gives the
/// code words back to your Watchlog until it starts again.
/// Like Watchlog, except that case doesn't matter for code words (4.1.0; [Triggers] AnyCase=no
/// puts it back): the code word must start a word, a mouse
/// click or a new window starts over, and a Space or Enter typed out of habit
/// right after is swallowed.
/// </summary>
internal static class KeyHook
{
    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string? name);
    [DllImport("user32.dll")] private static extern int ToUnicodeEx(uint vk, uint scan, byte[] state, StringBuilder buf, int size, uint flags, IntPtr layout);
    [DllImport("user32.dll")] private static extern IntPtr GetKeyboardLayout(uint thread);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] private static extern short GetKeyState(int vk);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr extra; }

    private const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;
    private const int WM_KEYDOWN = 0x100, WM_SYSKEYDOWN = 0x104;
    private const uint LLKHF_INJECTED = 0x10;
    private const string EndChars = "-()[]{}':;\"/\\,.?!\n\t ";
    /// <summary>The prefix your Watchlog gets while the new app has its code words.</summary>
    public const string Parked = ";;;";
    private const string None = "\u0001";

    private enum Kind { Template, Stamp, HandOff, Login }
    private sealed record Code(string Typed, Kind Kind, Template? Template, string Original, bool AnyCase, string User = "", string Win = "", string Pw = "", int Remind = 0);

    private static IntPtr _kb, _mouse;
    private static readonly HookProc KbProc = OnKey, MouseProc = OnMouse;
    private static readonly StringBuilder Buffer = new();
    private static IntPtr _lastWin;
    private static long _justFired;
    private static List<Code> _codes = new();
    private static TemplateSet? _set;

    public static bool On => _kb != IntPtr.Zero;
    public static int Count => _codes.Count(c => c.Kind == Kind.Template);

    /// <summary>The new app's own settings (this PC only): %LOCALAPPDATA%\Watchlog\new app.ini.</summary>
    public static string OwnFile => Path.Combine(Hands.Data.Paths.Data, "new app.ini");
    private static string SettingsFile => Hands.Data.Paths.Settings;
    private static WinIniStore Ini => WinIniStore.Instance;

    public static bool TakeOverWanted() =>
        Ini.Read(OwnFile, "Triggers", "TakeOver", "no").Trim().ToLowerInvariant() is "yes" or "1" or "on" or "true";

    /// <summary>The code word prefix you type (kept here while your Watchlog's is parked).</summary>
    public static string Prefix()
    {
        var own = Ini.Read(OwnFile, "Triggers", "Prefix", "").Trim();
        return own != "" ? own : Valid(Hands.Data.Cfg("Triggers", "Prefix", ";").Trim());
    }

    /// <summary>Watchlog's own check: 1 to 3 characters, no letters, digits, spaces, colons or backticks.</summary>
    private static string Valid(string p) =>
        p != "" && p.Length <= 3 && !System.Text.RegularExpressions.Regex.IsMatch(p, "[\\s:a-zA-Z0-9]") && !p.Contains('`') ? p : ";";

    /// <summary>Switches typed code words over to the new app (and remembers it for next time).</summary>
    public static void TakeOver()
    {
        Hands.Data = AppData.Load();
        Ini.Write(OwnFile, "Triggers", "TakeOver", "yes");
        Park();
        Start();
        if (!On)
            Unpark();
    }

    /// <summary>Gives typed code words back to your Watchlog (and remembers it).</summary>
    public static void GiveBack()
    {
        Stop();
        Unpark();
        Ini.Write(OwnFile, "Triggers", "TakeOver", "no");
        Hands.Activity("Typed code words off (given back to the old Watchlog if it is here)");
    }

    /// <summary>
    /// Parks your Watchlog's prefix. What was in settings.ini before is kept
    /// in new app.ini so it can be put back exactly. If you changed the prefix
    /// in Watchlog's Customize meanwhile, that becomes the one you type.
    /// </summary>
    public static void Park()
    {
        // no old AutoHotkey Watchlog here: nothing to keep quiet, and settings.ini stays as it is
        if (!FirstRun.OldWatchlog && Ini.Read(SettingsFile, "Triggers", "Prefix", None).Trim() != Parked)
            return;
        var raw = Ini.Read(SettingsFile, "Triggers", "Prefix", None);
        if (raw.Trim() == Parked)
        {
            Hotkeys.Park();
            return;
        }
        Ini.Write(OwnFile, "Triggers", "Prefix", Valid(Hands.Data.Cfg("Triggers", "Prefix", ";").Trim()));
        Ini.Write(OwnFile, "Triggers", "WasInSettings", raw == None ? "(none)" : raw);
        Ini.Write(SettingsFile, "Triggers", "Prefix", Parked);
        Hotkeys.Park();
        Hands.Activity("Old Watchlog's code word prefix parked (" + Parked + ")");
    }

    /// <summary>Puts your Watchlog's prefix back the way it was.</summary>
    public static void Unpark()
    {
        Hotkeys.Unpark();
        if (Ini.Read(SettingsFile, "Triggers", "Prefix", None).Trim() != Parked)
            return;
        var was = Ini.Read(OwnFile, "Triggers", "WasInSettings", "(none)");
        if (was == "(none)")
            Ini.DeleteKey(SettingsFile, "Triggers", "Prefix");
        else
            Ini.Write(SettingsFile, "Triggers", "Prefix", was);
        Hands.Activity("Old Watchlog's code word prefix put back");
    }

    /// <summary>
    /// Reads the code words again (templates, stamps, logins). Every 20 seconds
    /// while on, so a change to templates.txt or settings.ini is picked up.
    /// </summary>
    public static void Reload()
    {
        try
        {
            Hands.Data = AppData.Load();
            if (On && TakeOverWanted())
                Park();
            var set = TemplateParser.Load(Hands.Data.Paths, Hands.Data.Settings);
            var pfx = Prefix();
            var list = new List<Code>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            void Add(string trig, Kind kind, Template? t, bool anyCase = false, string user = "", string win = "", string pw = "", int remind = 0)
            {
                // Code words that don't start with ; are untouched by the prefix,
                // so your Watchlog still runs them: leave those to it.
                trig = trig.Trim();
                if (!trig.StartsWith(';') || trig.Length < 2)
                    return;
                var typed = Picker.Typed(trig, pfx);
                if (anyCase && list.Any(x => x.Typed.Equals(typed, StringComparison.OrdinalIgnoreCase)))
                    return;
                if (seen.Add(anyCase ? typed.ToLowerInvariant() : typed))
                    list.Add(new Code(typed, kind, t, trig, anyCase, user, win, pw, remind));
            }
            foreach (var s in new[] { ";dt", ";dd", ";t" })
                Add(s, Kind.Stamp, null, anyCase: true);
            // logins: [User] LoginTrigger/LoginUser, then [Login1] ... [Login9]
            var s0 = SettingsFile;
            var lu = Ini.Read(s0, "User", "LoginUser", "").Trim();
            if (lu != "")
                Add(Ini.Read(s0, "User", "LoginTrigger", ""), Kind.Login, null, user: lu, pw: Ini.Read(s0, "User", "LoginPassword", ""));
            for (int i = 1; i <= 9; i++)
            {
                var u = Ini.Read(s0, "Login" + i, "User", "").Trim();
                if (u != "")
                    Add(Ini.Read(s0, "Login" + i, "Trigger", ""), Kind.Login, null, user: u,
                        win: Ini.Read(s0, "Login" + i, "Window", "").Trim(), pw: Ini.Read(s0, "Login" + i, "Password", ""),
                        remind: int.TryParse(Ini.Read(s0, "Login" + i, "Remind", "").Trim(), out var rm) ? rm : 0);
            }
            // 4.1.0: code words fire in any case (;face, ;Face, or ;FACE with Caps Lock on),
            // unless settings.ini [Triggers] AnyCase=no
            bool anyCaseWords = Hands.Data.Cfg("Triggers", "AnyCase", "yes").Trim().ToLowerInvariant() is not ("no" or "off" or "0" or "false");
            foreach (var t in set.Templates)
                Add(t.Trigger, Runner.CanRun(t) ? Kind.Template : Kind.HandOff, t, anyCase: anyCaseWords);
            if (!set.Templates.Any(t => t.Trigger.StartsWith(";count", StringComparison.OrdinalIgnoreCase)))
                Add(";count", Kind.HandOff, null, anyCase: true);
            // longest first, so ;dt wins over ;d... and ;jackw over ;jack
            list.Sort((a, b) => b.Typed.Length.CompareTo(a.Typed.Length));
            _set = set;
            _codes = list;
            if (!_remindersResumed)
            {
                _remindersResumed = true;
                Sds.ResumeResign();
                Logins.ResumeReminders(list.Where(c => c.Kind == Kind.Login && c.Remind > 0).Select(c => (c.Typed, c.User, c.Remind)));
            }
            _autoOn = Autocorrect.EverywhereOn() && Autocorrect.Enabled();
            _auto = _autoOn ? Autocorrect.Map().Where(kv => !kv.Key.Contains(':') && !kv.Key.Contains('`')).ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase) : new(StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            Hands.Activity("Code words not read again: " + ex.Message);
        }
    }

    public static void Start()
    {
        if (On)
            return;
        Reload();
        var mod = GetModuleHandle(Process.GetCurrentProcess().MainModule?.ModuleName);
        _kb = SetWindowsHookEx(WH_KEYBOARD_LL, KbProc, mod, 0);
        _mouse = SetWindowsHookEx(WH_MOUSE_LL, MouseProc, mod, 0);
        if (_kb == IntPtr.Zero)
            Hands.Activity("Windows wouldn't let Watchlog watch typing (error " + Marshal.GetLastWin32Error() + ")");
        else
            Hands.Activity("Typed code words on (" + Count + " code words)");
    }

    public static void Stop()
    {
        if (_kb != IntPtr.Zero)
            UnhookWindowsHookEx(_kb);
        if (_mouse != IntPtr.Zero)
            UnhookWindowsHookEx(_mouse);
        _kb = _mouse = IntPtr.Zero;
        Buffer.Clear();
    }

    private static IntPtr OnMouse(int code, IntPtr wParam, IntPtr lParam)
    {
        // a click (left, right or middle button down) starts over
        if (code >= 0 && wParam.ToInt32() is 0x201 or 0x204 or 0x207)
            Buffer.Clear();
        return CallNextHookEx(_mouse, code, wParam, lParam);
    }

    private static bool Down(int vk) => (Native.GetAsyncKeyState(vk) & 0x8000) != 0;

    private static IntPtr OnKey(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code < 0 || (wParam.ToInt32() != WM_KEYDOWN && wParam.ToInt32() != WM_SYSKEYDOWN))
            return CallNextHookEx(_kb, code, wParam, lParam);
        var k = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
        if ((k.flags & LLKHF_INJECTED) != 0)
            return CallNextHookEx(_kb, code, wParam, lParam);
        uint vk = k.vkCode;
        // a Space or Enter out of habit right after a code word fired
        if ((vk == 0x20 || vk == 0x0D) && Environment.TickCount64 - _justFired < 500)
            return (IntPtr)1;
        var fore = Native.GetForegroundWindow();
        if (fore != _lastWin)
        {
            Buffer.Clear();
            _lastWin = fore;
        }
        if (vk == 0x14 && CapsGuard.Handle())
            return (IntPtr)1;
        if (vk is 0x10 or 0xA0 or 0xA1 or 0x11 or 0xA2 or 0xA3 or 0x12 or 0xA4 or 0xA5 or 0x14 or 0x5B or 0x5C)
            return CallNextHookEx(_kb, code, wParam, lParam);
        if (vk == 0x08)
        {
            if (Buffer.Length > 0)
                Buffer.Length--;
            return CallNextHookEx(_kb, code, wParam, lParam);
        }
        bool ctrl = Down(0x11), alt = Down(0x12);
        if ((ctrl && !alt) || (alt && !ctrl) || Down(0x5B) || Down(0x5C))
        {
            Buffer.Clear();
            return CallNextHookEx(_kb, code, wParam, lParam);
        }
        var state = new byte[256];
        if (Down(0x10)) state[0x10] = 0x80;
        if (ctrl && alt) { state[0x11] = 0x80; state[0x12] = 0x80; }
        if ((GetKeyState(0x14) & 1) != 0) state[0x14] = 1;
        var sb = new StringBuilder(8);
        var layout = GetKeyboardLayout(GetWindowThreadProcessId(fore, out _));
        int n = ToUnicodeEx(vk, k.scanCode, state, sb, sb.Capacity, 4, layout);
        if (n <= 0)
        {
            // arrows, Home, End, Delete, F-keys...: start over
            if (n == 0)
                Buffer.Clear();
            return CallNextHookEx(_kb, code, wParam, lParam);
        }
        var typed = sb.ToString(0, n);
        if (typed.Length == 1 && (EndChars.Contains(typed[0]) || typed[0] == '\r') && !IsOurs(fore) && TryAutocorrect(typed[0], fore))
            return (IntPtr)1;   // the key is typed again after the fixed word
        if (typed is "\r" or "\n" or "\t" or "\u001b")
        {
            Buffer.Clear();
            return CallNextHookEx(_kb, code, wParam, lParam);
        }
        Buffer.Append(typed);
        if (Buffer.Length > 60)
            Buffer.Remove(0, Buffer.Length - 60);
        if (IsOurs(fore))
            return CallNextHookEx(_kb, code, wParam, lParam);
        var text = Buffer.ToString();
        foreach (var c in _codes)
        {
            if (!text.EndsWith(c.Typed, c.AnyCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                continue;
            int before = text.Length - c.Typed.Length - 1;
            if (before >= 0 && !EndChars.Contains(text[before]))
                continue;
            Buffer.Clear();
            _justFired = c.Kind == Kind.Template ? Environment.TickCount64 : 0;
            var target = fore;
            long started = Environment.TickCount64;
            var set = _set!;
            Application.Current.Dispatcher.BeginInvoke(() => Fire(set, c, target, started));
            return (IntPtr)1;   // the last letter never reaches the program
        }
        return CallNextHookEx(_kb, code, wParam, lParam);
    }

    private static bool _remindersResumed;
    private static bool _autoOn;
    private static Dictionary<string, string> _auto = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A word from autocorrect.txt finished with a space or punctuation: it is retyped as the fix (nothing goes on the clipboard).</summary>
    private static bool TryAutocorrect(char end, IntPtr fore)
    {
        if (!_autoOn || _auto.Count == 0)
            return false;
        var text = Buffer.ToString();
        int i = text.Length;
        while (i > 0 && (char.IsLetterOrDigit(text[i - 1])))
            i--;
        var word = text[i..];
        if (word.Length == 0 || (i == 0 && Buffer.Length >= 60))
            return false;
        // a code word's own letters (;jack) are never fixed
        if (i > 0 && Prefix().Contains(text[i - 1]))
            return false;
        if (i > 0 && !EndChars.Contains(text[i - 1]))
            return false;
        if (!_auto.TryGetValue(word, out var rep) || rep == word)
            return false;
        rep = Autocorrect.HotstringCase(word, rep);
        Buffer.Clear();
        Autocorrect.Count(word, rep);
        int len = word.Length;
        Runner.OnHands(() =>
        {
            Native.WaitForModifiersUp();
            for (int k = 0; k < len; k++)
                Native.PressKey(0x08);
            Native.TypeText(rep);
            if (end is '\r' or '\n')
                Native.PressKey(0x0D);
            else if (end == '\t')
                Native.PressKey(0x09);
            else
                Native.TypeText(end.ToString());
        });
        return true;
    }

    private static readonly int OwnPid = Environment.ProcessId;

    private static bool IsOurs(IntPtr hwnd)
    {
        GetWindowThreadProcessId(hwnd, out var pid);
        return pid == OwnPid;
    }

    private static void Fire(TemplateSet set, Code c, IntPtr target, long started)
    {
        int len = c.Typed.Length;
        if (c.Kind != Kind.Template)
        {
            Runner.OnHands(() =>
            {
                // take back the letters that reached the program (all but the last)
                for (int i = 0; i < len - 1; i++)
                    Native.PressKey(0x08);
                if (c.Kind == Kind.Stamp)
                {
                    var now = DateTime.Now;
                    var key = c.Original.ToLowerInvariant();
                    var stamp = key switch
                    {
                        ";t" => "@" + now.ToString("HH:mm"),
                        ";dd" => now.ToString("yyyy-MM-dd"),
                        _ => now.ToString("yyyy-MM-dd") + " @" + now.ToString("HH:mm"),
                    };
                    Native.TypeText(stamp);
                    Runner.Count("stamp", stamp.Length - key.Length, "Stamp " + key);
                }
                else if (c.Kind == Kind.Login)
                    Logins.Type(c.Typed, c.User, c.Win, c.Pw, c.Remind);
                else
                {
                    // ;count opens the count sheet
                    Application.Current.Dispatcher.BeginInvoke(() => CountSheetWindow.ShowSheet());
                }
            });
            return;
        }
        var t = c.Template!;
        for (int i = 0; i < len - 1; i++)
            Native.PressKey(0x08);
        try
        {
            var pickerFile = Path.Combine(Hands.Data.Paths.Data, "picker.ini");
            Picker.NotePick(WinIniStore.Instance, pickerFile, "t:" + t.Trigger.ToLowerInvariant(), Picker.ReadRecent(IniFile.Load(pickerFile)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        Runner.RunTemplate(set, t, target, len, started);
    }
}
