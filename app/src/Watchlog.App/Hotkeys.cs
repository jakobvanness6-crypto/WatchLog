using System.Windows.Interop;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// Watchlog's shortcut keys (HotkeyDefs in v3.40.4), same ids and keys, and
/// changeable the same way (settings.ini [Hotkeys] id=). While the new app
/// has taken over, each key it can do is parked in your Watchlog (set to a
/// key nobody presses, like Ctrl+Alt+Shift+Win+F13) so the new app can take
/// it; what was there is kept in new app.ini and put back on Give back.
/// </summary>
internal static class Hotkeys
{
    public sealed record Def(string Id, string Key, string Label)
    {
        public Action? Run { get; set; }
        public bool Registered { get; set; }
        public string Used { get; set; } = "";
    }

    public static readonly List<Def> Defs = new()
    {
        new("find", "^!Space", "find a template"),
        new("callpad", "^!n", "call pad"),
        new("quicknote", "^!q", "add a quick note"),
        new("notes", "^!o", "open notes"),
        new("journal", "^!j", "shift journal"),
        new("start", "^!l", "start of shift"),
        new("end", "$^!+l", "end of shift"),
        new("home", "^!m", "Watchlog home"),
        new("editor", "$^!e", "template editor"),
        new("wininfo", "^!i", "window info"),
        new("savelayout", "^!+s", "save window layout"),
        new("restorelayout", "^!w", "put windows back"),
        new("sdslogout", "^!k", "log out of SDS"),
        new("alertclear", "^!a", "clear all Alert Grid alerts"),
        new("alertteach", "^!+a", "teach Alert Grid the clicks"),
        new("itraknew", "^!d", "new daily log in iTrak"),
        new("itrakteach", "^!+i", "teach iTrak the click"),
        new("entrypick", "^!f", "full-entry log"),
        new("entryteach", "^!+f", "teach the daily log fields"),
        new("repeatlog", "$^!+r", "repeat the last full-entry log"),
        new("incident", "^!+n", "incident report from the open daily log"),
        new("endnow", "^!+e", "End Time Now in the open daily log"),
        new("count", "^!t", "count sheet: stamp the next line"),
        new("countsheet", "^!+t", "count sheet: show it"),
        new("dashboard", "^!+d", "shift dashboard"),
        new("cheat", "^!h", "cheat sheet"),
        new("pause", "^!p", "pause all shortcuts"),
        new("reload", "^!r", "restart the app"),
    };

    private const int BaseId = 100, PlusId = 99, AppId = 300;

    /// <summary>The app switching keys (Ctrl+Alt+letter): Teams, Outlook... from [AppN] and the built-in four.</summary>
    public sealed record AppKey(string Letter, string Name, string Win, string Path, Action Run) { public bool Registered { get; set; } }
    public static List<AppKey> Apps = new();
    private static WinIniStore Ini => WinIniStore.Instance;
    private static string Own => KeyHook.OwnFile;
    private static string Settings => Hands.Data.Paths.Settings;
    private const string None = "\u0001";
    private static IntPtr _hwnd;
    public static Action? PlusRun;
    public static bool PlusRegistered;

    /// <summary>A key nobody presses, different for each shortcut.</summary>
    private static string ParkedKey(int i) => new[] { "^!+#", "^!#", "^+#" }[i / 12] + "F" + (13 + i % 12);

    private static bool IsParked(string v) => System.Text.RegularExpressions.Regex.IsMatch(v.Trim(), @"^\^[!+]{1,2}#F(1[3-9]|2[0-4])$");

    public static Def? Get(string id) => Defs.FirstOrDefault(d => d.Id == id);

    /// <summary>The key for a shortcut: yours (kept while parked), else settings, else the standard one.</summary>
    public static string KeyOf(Def d)
    {
        var own = Ini.Read(Own, "Hotkeys", d.Id, "").Trim();
        if (own != "")
            return own;
        var v = Hands.Data.Cfg("Hotkeys", d.Id, "").Trim();
        return v == "" || IsParked(v) ? d.Key : v;
    }

    public static string PlusSetting()
    {
        var own = Ini.Read(Own, "Hotkeys", "CallPad.Key", "").Trim();
        return own != "" ? own : Hands.Data.Cfg("CallPad", "Key", "NumpadAdd").Trim();
    }

    public static string Label(string k)
    {
        k = k.TrimStart('$', '~', '*');
        var out_ = "";
        while (k.Length > 1 && "^!+#<>".Contains(k[0]))
        {
            out_ += k[0] switch { '^' => "Ctrl+", '!' => "Alt+", '+' => "Shift+", '#' => "Win+", _ => "" };
            k = k[1..];
        }
        return out_ + (k.Length == 1 ? k.ToUpperInvariant() : k);
    }

    public static string LabelOf(string id) => Get(id) is { } d ? Label(KeyOf(d)) : "";

    /// <summary>Parks the shortcuts the new app does (and the + key of the call pad) in your Watchlog.</summary>
    public static void Park()
    {
        for (int i = 0; i < Defs.Count; i++)
        {
            var d = Defs[i];
            if (d.Run is null)
                continue;
            var raw = Ini.Read(Settings, "Hotkeys", d.Id, None);
            if (raw != None && IsParked(raw))
                continue;
            Ini.Write(Own, "Hotkeys", d.Id, raw == None || raw.Trim() == "" ? d.Key : raw.Trim());
            Ini.Write(Own, "HotkeysWas", d.Id, raw == None ? "(none)" : raw);
            Ini.Write(Settings, "Hotkeys", d.Id, ParkedKey(i));
        }
        if (PlusRun is not null)
        {
            var raw = Ini.Read(Settings, "CallPad", "Key", None);
            if (raw.Trim() != "off")
            {
                Ini.Write(Own, "Hotkeys", "CallPad.Key", raw == None || raw.Trim() == "" ? "NumpadAdd" : raw.Trim());
                Ini.Write(Own, "HotkeysWas", "CallPad.Key", raw == None ? "(none)" : raw);
                Ini.Write(Settings, "CallPad", "Key", "off");
            }
        }
    }

    /// <summary>Puts your Watchlog's shortcut keys back the way they were.</summary>
    public static void Unpark()
    {
        foreach (var d in Defs)
        {
            var was = Ini.Read(Own, "HotkeysWas", d.Id, None);
            if (was == None)
                continue;
            if (IsParked(Ini.Read(Settings, "Hotkeys", d.Id, "")))
            {
                if (was == "(none)")
                    Ini.DeleteKey(Settings, "Hotkeys", d.Id);
                else
                    Ini.Write(Settings, "Hotkeys", d.Id, was);
            }
            Ini.DeleteKey(Own, "HotkeysWas", d.Id);
            Ini.DeleteKey(Own, "Hotkeys", d.Id);
        }
        var pw = Ini.Read(Own, "HotkeysWas", "CallPad.Key", None);
        if (pw != None)
        {
            if (Ini.Read(Settings, "CallPad", "Key", "").Trim() == "off")
            {
                if (pw == "(none)")
                    Ini.DeleteKey(Settings, "CallPad", "Key");
                else
                    Ini.Write(Settings, "CallPad", "Key", pw);
            }
            Ini.DeleteKey(Own, "HotkeysWas", "CallPad.Key");
            Ini.DeleteKey(Own, "Hotkeys", "CallPad.Key");
        }
    }

    /// <summary>Takes every key it can (again); keys your Watchlog still holds are tried again later.</summary>
    public static void RegisterAll(IntPtr hwnd)
    {
        _hwnd = hwnd;
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < Defs.Count; i++)
        {
            var d = Defs[i];
            if (d.Run is null)
                continue;
            var k = KeyOf(d);
            var norm = k.TrimStart('$', '~', '*').ToLowerInvariant();
            if (d.Registered && d.Used == norm)
            {
                used.Add(norm);
                continue;
            }
            if (d.Registered)
            {
                Native.UnregisterHotKey(hwnd, BaseId + i);
                d.Registered = false;
            }
            if (used.Contains(norm) || Hotkey.Parse(k) is not { } key)
                continue;
            if (Native.RegisterHotKey(hwnd, BaseId + i, key.Modifiers | Native.MOD_NOREPEAT, key.Vk))
            {
                d.Registered = true;
                d.Used = norm;
                used.Add(norm);
            }
            else if (d.Id == "find" && Hotkey.Parse("^!+Space") is { } alt
                && Native.RegisterHotKey(hwnd, BaseId + i, alt.Modifiers | Native.MOD_NOREPEAT, alt.Vk))
            {
                d.Registered = true;
                d.Used = "^!+space";
            }
        }
        for (int i = 0; i < Apps.Count; i++)
        {
            var a = Apps[i];
            if (a.Registered || used.Contains("^!" + a.Letter.ToLowerInvariant()))
                continue;
            if (Native.RegisterHotKey(hwnd, AppId + i, Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_NOREPEAT, (uint)char.ToUpperInvariant(a.Letter[0])))
                a.Registered = true;
        }
        var plus = PlusSetting().ToLowerInvariant();
        bool want = PlusRun is not null && plus is not ("off" or "no" or "0" or "false" or "none");
        if (want && !PlusRegistered)
            PlusRegistered = Native.RegisterHotKey(hwnd, PlusId, 0, 0x6B);
        else if (!want && PlusRegistered)
        {
            Native.UnregisterHotKey(hwnd, PlusId);
            PlusRegistered = false;
        }
    }

    /// <summary>While paused: only Pause and Restart stay on (SCRIPT CONTROLS in Watchlog.ahk keep working when paused).</summary>
    public static void RegisterControls(IntPtr hwnd)
    {
        _hwnd = hwnd;
        for (int i = 0; i < Defs.Count; i++)
        {
            var d = Defs[i];
            if (d.Id is not ("pause" or "reload") || d.Run is null || d.Registered)
                continue;
            if (Hotkey.Parse(KeyOf(d)) is { } key && Native.RegisterHotKey(hwnd, BaseId + i, key.Modifiers | Native.MOD_NOREPEAT, key.Vk))
            {
                d.Registered = true;
                d.Used = KeyOf(d).TrimStart('$', '~', '*').ToLowerInvariant();
            }
        }
    }

    public static void UnregisterAll()
    {
        for (int i = 0; i < Defs.Count; i++)
            if (Defs[i].Registered)
            {
                Native.UnregisterHotKey(_hwnd, BaseId + i);
                Defs[i].Registered = false;
            }
        for (int i = 0; i < Apps.Count; i++)
            if (Apps[i].Registered)
            {
                Native.UnregisterHotKey(_hwnd, AppId + i);
                Apps[i].Registered = false;
            }
        if (PlusRegistered)
            Native.UnregisterHotKey(_hwnd, PlusId);
        PlusRegistered = false;
    }

    /// <summary>The + key, let go for a moment so it types a + (in the app's own boxes).</summary>
    public static void TypePlus()
    {
        Native.UnregisterHotKey(_hwnd, PlusId);
        Native.PressKey(0x6B);
        System.Windows.Application.Current.Dispatcher.BeginInvoke(() => PlusRegistered = Native.RegisterHotKey(_hwnd, PlusId, 0, 0x6B),
            System.Windows.Threading.DispatcherPriority.Background);
    }

    /// <summary>WM_HOTKEY: true when it was one of these.</summary>
    public static bool Handle(int id)
    {
        if (id == PlusId)
            return false;
        if (id >= AppId && id - AppId < Apps.Count)
        {
            var a = Apps[id - AppId];
            System.Windows.Application.Current.Dispatcher.BeginInvoke(() => Runner.OnHands(() => a.Run()));
            return true;
        }
        int i = id - BaseId;
        if (i < 0 || i >= Defs.Count || Defs[i].Run is not { } run)
            return false;
        var name = Defs[i].Id;
        System.Windows.Application.Current.Dispatcher.BeginInvoke(() =>
        {
            try { run(); }
            catch (Exception ex) { Hands.Activity("Shortcut " + name + " failed: " + ex.Message); }
        });
        return true;
    }

    public static bool IsPlus(int id) => id == PlusId;

    /// <summary>For the left side: which keys the new app has, and which your Watchlog still holds.</summary>
    public static string Summary()
    {
        var missing = Defs.Where(d => d.Run is not null && !d.Registered).Select(d => Label(KeyOf(d))).ToList();
        var find = Get("find")!;
        var s = find.Registered ? "Quick picker: " + Label(find.Used == "^!+space" ? "^!+Space" : KeyOf(find)) : "Quick picker key is taken";
        s += "\nCall pad: " + (Get("callpad")!.Registered ? LabelOf("callpad") : "key taken") + (PlusRegistered ? " or Numpad +" : "");
        if (missing.Count > 0)
            s += (FirstRun.OldWatchlog ? "\nStill held by your old Watchlog: " : "\nTaken by another program (change it on the Keys page): ") + string.Join(", ", missing);
        return s;
    }
}
