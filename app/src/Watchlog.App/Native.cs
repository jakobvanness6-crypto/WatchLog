using System.Runtime.InteropServices;

namespace Watchlog.App;

/// <summary>The few Windows functions the app needs: a global shortcut, typing keys, and window focus.</summary>
internal static class Native
{
    public const int WM_HOTKEY = 0x0312;
    public const uint MOD_ALT = 0x1, MOD_CONTROL = 0x2, MOD_SHIFT = 0x4, MOD_WIN = 0x8, MOD_NOREPEAT = 0x4000;

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr FindWindow(string? lpClassName, string lpWindowName);

    [DllImport("user32.dll")]
    public static extern short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern short VkKeyScan(char ch);

    [DllImport("user32.dll")]
    public static extern uint MapVirtualKey(uint uCode, uint uMapType);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x2, KEYEVENTF_UNICODE = 0x4, KEYEVENTF_EXTENDEDKEY = 0x1;

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx, dy;
        public uint mouseData, dwFlags, time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk, wScan;
        public uint dwFlags, time;
        public IntPtr dwExtraInfo;
    }

    private static INPUT Key(ushort vk, bool up)
    {
        uint flags = up ? KEYEVENTF_KEYUP : 0;
        // arrows, Insert/Delete, Home/End, PgUp/PgDn need the extended flag
        if (vk is >= 0x21 and <= 0x28 or 0x2D or 0x2E)
            flags |= KEYEVENTF_EXTENDEDKEY;
        return new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion { ki = new KEYBDINPUT { wVk = vk, wScan = (ushort)MapVirtualKey(vk, 0), dwFlags = flags } },
        };
    }

    private static INPUT Unicode(char c, bool up) => new()
    {
        type = INPUT_KEYBOARD,
        U = new InputUnion { ki = new KEYBDINPUT { wVk = 0, wScan = c, dwFlags = KEYEVENTF_UNICODE | (up ? KEYEVENTF_KEYUP : 0) } },
    };

    private static void Send(List<INPUT> inputs)
    {
        if (inputs.Count > 0)
            SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<INPUT>());
    }

    public const ushort VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12, VK_LWIN = 0x5B, VK_RETURN = 0x0D;

    /// <summary>Types text as real key presses (the way a person types it), so Watchlog's code words fire.
    /// Characters with no key on this keyboard layout are sent as Unicode.</summary>
    public static void TypeText(string text) => TypeText(text, 8, 0);

    /// <summary>Types text key by key: each key held for press ms, then delay ms before the next.</summary>
    public static void TypeText(string text, int delay, int press)
    {
        foreach (var c in text)
        {
            if (press > 0)
            {
                TypeOne(c, press);
                Thread.Sleep(delay);
                continue;
            }
            var inputs = new List<INPUT>();
            short scan = VkKeyScan(c);
            if (scan == -1)
            {
                inputs.Add(Unicode(c, false));
                inputs.Add(Unicode(c, true));
            }
            else
            {
                var vk = (ushort)(scan & 0xFF);
                int shift = (scan >> 8) & 0xFF;
                if ((shift & 1) != 0) inputs.Add(Key(VK_SHIFT, false));
                if ((shift & 2) != 0) inputs.Add(Key(VK_CONTROL, false));
                if ((shift & 4) != 0) inputs.Add(Key(VK_MENU, false));
                inputs.Add(Key(vk, false));
                inputs.Add(Key(vk, true));
                if ((shift & 4) != 0) inputs.Add(Key(VK_MENU, true));
                if ((shift & 2) != 0) inputs.Add(Key(VK_CONTROL, true));
                if ((shift & 1) != 0) inputs.Add(Key(VK_SHIFT, true));
            }
            Send(inputs);
            Thread.Sleep(delay);
        }
    }

    private static void TypeOne(char c, int press)
    {
        short scan = VkKeyScan(c);
        if (scan == -1)
        {
            Send(new List<INPUT> { Unicode(c, false) });
            Thread.Sleep(press);
            Send(new List<INPUT> { Unicode(c, true) });
            return;
        }
        var vk = (ushort)(scan & 0xFF);
        int shift = (scan >> 8) & 0xFF;
        var down = new List<INPUT>();
        if ((shift & 1) != 0) down.Add(Key(VK_SHIFT, false));
        if ((shift & 2) != 0) down.Add(Key(VK_CONTROL, false));
        if ((shift & 4) != 0) down.Add(Key(VK_MENU, false));
        down.Add(Key(vk, false));
        Send(down);
        Thread.Sleep(press);
        var up = new List<INPUT> { Key(vk, true) };
        if ((shift & 4) != 0) up.Add(Key(VK_MENU, true));
        if ((shift & 2) != 0) up.Add(Key(VK_CONTROL, true));
        if ((shift & 1) != 0) up.Add(Key(VK_SHIFT, true));
        Send(up);
    }

    /// <summary>Presses a shortcut like Ctrl+Alt+F.</summary>
    public static void PressChord(Hotkey k)
    {
        var mods = new List<ushort>();
        if ((k.Modifiers & MOD_CONTROL) != 0) mods.Add(VK_CONTROL);
        if ((k.Modifiers & MOD_ALT) != 0) mods.Add(VK_MENU);
        if ((k.Modifiers & MOD_SHIFT) != 0) mods.Add(VK_SHIFT);
        if ((k.Modifiers & MOD_WIN) != 0) mods.Add(VK_LWIN);
        var inputs = new List<INPUT>();
        foreach (var m in mods)
            inputs.Add(Key(m, false));
        inputs.Add(Key((ushort)k.Vk, false));
        inputs.Add(Key((ushort)k.Vk, true));
        for (int i = mods.Count - 1; i >= 0; i--)
            inputs.Add(Key(mods[i], true));
        Send(inputs);
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLongW(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] private static extern int SetWindowLongW(IntPtr h, int i, int v);

    /// <summary>Mouse clicks pass through the window (WS_EX_TRANSPARENT, layered, tool window).</summary>
    public static void SetClickThrough(IntPtr h) => SetWindowLongW(h, -20, GetWindowLongW(h, -20) | 0x20 | 0x80000 | 0x80);

    public static void PressKey(ushort vk)
    {
        Send(new List<INPUT> { Key(vk, false), Key(vk, true) });
    }

    /// <summary>Waits (up to a second) until Ctrl, Alt, Shift and Win are let go, so typed keys don't become shortcuts.</summary>
    public static void WaitForModifiersUp()
    {
        for (int i = 0; i < 50; i++)
        {
            bool down = false;
            foreach (var vk in new[] { VK_SHIFT, VK_CONTROL, VK_MENU, VK_LWIN, (ushort)0x5C })
                down |= (GetAsyncKeyState(vk) & 0x8000) != 0;
            if (!down)
                return;
            Thread.Sleep(20);
        }
    }
}

/// <summary>A shortcut, read from Watchlog's AutoHotkey style (^ Ctrl, ! Alt, + Shift, # Win), like ^!Space.</summary>
public readonly record struct Hotkey(uint Modifiers, uint Vk, string Text)
{
    public static Hotkey? Parse(string s)
    {
        s = s.Trim();
        uint mods = 0;
        int i = 0;
        while (i < s.Length && s.Length - i > 1 && "^!+#$*~<>".Contains(s[i]))
        {
            mods |= s[i] switch
            {
                '^' => Native.MOD_CONTROL,
                '!' => Native.MOD_ALT,
                '+' => Native.MOD_SHIFT,
                '#' => Native.MOD_WIN,
                _ => 0u,
            };
            i++;
        }
        var key = s[i..];
        uint vk = key.ToLowerInvariant() switch
        {
            "space" => 0x20,
            "enter" => 0x0D,
            "tab" => 0x09,
            "esc" or "escape" => 0x1B,
            "numpadadd" => 0x6B,
            "numpadsub" => 0x6D,
            "numpadmult" => 0x6A,
            "numpaddiv" => 0x6F,
            "pause" => 0x13,
            "insert" or "ins" => 0x2D,
            "home" => 0x24,
            "end" => 0x23,
            _ => 0,
        };
        if (vk == 0 && key.Length >= 2 && (key[0] == 'F' || key[0] == 'f') && int.TryParse(key[1..], out var f) && f is >= 1 and <= 24)
            vk = (uint)(0x70 + f - 1);
        if (vk == 0 && key.Length == 1)
        {
            short scan = Native.VkKeyScan(char.ToLowerInvariant(key[0]));
            if (scan != -1)
                vk = (uint)(scan & 0xFF);
        }
        if (vk == 0)
            return null;
        var parts = new List<string>();
        if ((mods & Native.MOD_CONTROL) != 0) parts.Add("Ctrl");
        if ((mods & Native.MOD_ALT) != 0) parts.Add("Alt");
        if ((mods & Native.MOD_SHIFT) != 0) parts.Add("Shift");
        if ((mods & Native.MOD_WIN) != 0) parts.Add("Win");
        parts.Add(key.Length == 1 ? key.ToUpperInvariant() : char.ToUpperInvariant(key[0]) + key[1..]);
        return new Hotkey(mods, vk, string.Join("+", parts));
    }
}
