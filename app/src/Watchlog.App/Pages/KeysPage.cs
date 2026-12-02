using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Watchlog.Core;

namespace Watchlog.App.Pages;

/// <summary>Keys: every shortcut, whether Watchlog got it or another program holds it, change one by pressing the new keys.</summary>
public sealed class KeysPage : IPage
{
    public event EventHandler? Changed { add { } remove { } }

    public UIElement Build(AppData d, MainWindow window)
    {
        var page = new StackPanel { MaxWidth = 820, HorizontalAlignment = HorizontalAlignment.Left };
        page.Children.Add(Ui.Header("Keys", "Every Watchlog shortcut. Press Change, then the new keys. A key another program already holds shows in amber."));

        var ini = WinIniStore.Instance;
        var list = new StackPanel();
        bool first = true;
        foreach (var def in Hotkeys.Defs.Where(x => x.Run is not null))
        {
            if (!first)
                list.Children.Add(Ui.Divider());
            first = false;
            var row = new DockPanel();
            var own = ini.Read(KeyHook.OwnFile, "Hotkeys", def.Id, "").Trim();
            var changed = own != "" && !own.Equals(def.Key, StringComparison.OrdinalIgnoreCase);

            var reset = Ui.MakeButton("Standard key", (_, _) =>
            {
                ini.DeleteKey(KeyHook.OwnFile, "Hotkeys", def.Id);
                Hands.Activity("Shortcut " + def.Id + " back to its standard key");
                window.ReloadKeys();
                window.Refresh();
            });
            reset.Visibility = changed ? Visibility.Visible : Visibility.Collapsed;
            DockPanel.SetDock(reset, Dock.Right);
            row.Children.Add(reset);
            var change = Ui.MakeButton("Change", (_, _) => Capture(def, window));
            DockPanel.SetDock(change, Dock.Right);
            row.Children.Add(change);

            var key = Ui.Text(Hotkeys.Label(Hotkeys.KeyOf(def)), 13, FontWeights.SemiBold, def.Registered ? "Accent" : "Amber", wrap: false);
            key.FontFamily = new System.Windows.Media.FontFamily("Cascadia Mono, Consolas");
            key.Width = 190;
            key.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(key, Dock.Left);
            row.Children.Add(key);
            var text = def.Label + (def.Registered ? "" : "   (another program holds this key)");
            var label = Ui.Text(text, 14);
            label.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(label);
            list.Children.Add(row);
        }
        page.Children.Add(Ui.Section("Shortcut keys", list));

        if (Hotkeys.Apps.Count > 0)
        {
            var apps = new StackPanel();
            foreach (var a in Hotkeys.Apps)
            {
                var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
                var k = Ui.Text("Ctrl+Alt+" + a.Letter.ToUpperInvariant(), 13, FontWeights.SemiBold, a.Registered ? "Accent" : "Amber", wrap: false);
                k.Width = 190;
                row.Children.Add(k);
                row.Children.Add(Ui.Text("switch to " + a.Name + " (or open it); again to minimise it", 14));
                apps.Children.Add(row);
            }
            apps.Children.Add(Ui.Text("These come from the [AppN] lines in settings.ini (or the team's list). The Teams, Outlook, Spotify and browser keys are built in.", 12, brush: "TextDim"));
            page.Children.Add(Ui.Section("App keys", apps));
        }
        return page;
    }

    /// <summary>A small window that waits for the new keys.</summary>
    private static void Capture(Hotkeys.Def def, MainWindow main)
    {
        var win = new Window
        {
            Title = "Change a shortcut key", SizeToContent = SizeToContent.WidthAndHeight, MinWidth = 420, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = main, Topmost = true,
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI"),
        };
        win.SetResourceReference(Window.BackgroundProperty, "Surface");
        var p = new StackPanel { Margin = new Thickness(22) };
        p.Children.Add(Ui.Text("New key for: " + def.Label, 15, FontWeights.SemiBold));
        var shown = Ui.Text("Press the keys now (hold Ctrl or Alt, then a letter, number or F key)", 14, brush: "TextDim");
        shown.Margin = new Thickness(0, 12, 0, 6);
        p.Children.Add(shown);
        var warn = Ui.Text("Esc cancels.", 12.5, brush: "TextDim");
        p.Children.Add(warn);
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
        bar.Children.Add(Ui.MakeButton("Cancel", (_, _) => win.Close()));
        p.Children.Add(bar);
        win.Content = p;

        win.PreviewKeyDown += (_, e) =>
        {
            e.Handled = true;
            var key = e.Key == Key.System ? e.SystemKey : e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key;
            if (key == Key.Escape && Keyboard.Modifiers == ModifierKeys.None)
            {
                win.Close();
                return;
            }
            if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.System or Key.None)
                return;
            var mods = Keyboard.Modifiers;
            var name = NameOf(key);
            if (name == "")
            {
                warn.Text = "That key can't be used. Try a letter, a number or an F key.";
                return;
            }
            if ((mods & (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Windows)) == 0)
            {
                warn.Text = "Hold Ctrl or Alt as well, or the key would stop working in every other program.";
                return;
            }
            var text = ((mods & ModifierKeys.Control) != 0 ? "^" : "") + ((mods & ModifierKeys.Alt) != 0 ? "!" : "")
                + ((mods & ModifierKeys.Shift) != 0 ? "+" : "") + ((mods & ModifierKeys.Windows) != 0 ? "#" : "") + name;
            if (Hotkey.Parse(text) is not { } hk)
            {
                warn.Text = "That combination can't be used.";
                return;
            }
            var norm = text.ToLowerInvariant();
            var clash = Hotkeys.Defs.FirstOrDefault(o => o.Id != def.Id && o.Run is not null
                && Hotkeys.KeyOf(o).TrimStart('$', '~', '*').ToLowerInvariant() == norm);
            if (clash is not null)
            {
                warn.Text = hk.Text + " already does \"" + clash.Label + "\". Pick another.";
                return;
            }
            WinIniStore.Instance.Write(KeyHook.OwnFile, "Hotkeys", def.Id, text);
            Hands.Activity("Shortcut " + def.Id + " changed to " + hk.Text);
            win.Close();
            main.ReloadKeys();
            main.Refresh();
            if (!def.Registered)
                Toast.Box(hk.Text + " is held by another program, so " + def.Label + " doesn't work on it yet. Pick a different key.", "Change a shortcut key");
        };
        win.ShowDialog();
    }

    private static string NameOf(Key k)
    {
        if (k >= Key.A && k <= Key.Z)
            return ((char)('a' + (k - Key.A))).ToString();
        if (k >= Key.D0 && k <= Key.D9)
            return ((char)('0' + (k - Key.D0))).ToString();
        if (k >= Key.F1 && k <= Key.F24)
            return "F" + (k - Key.F1 + 1);
        return k switch
        {
            Key.Space => "Space",
            Key.Enter => "Enter",
            Key.Tab => "Tab",
            Key.Add => "NumpadAdd",
            Key.Subtract => "NumpadSub",
            Key.Multiply => "NumpadMult",
            Key.Divide => "NumpadDiv",
            Key.Pause => "Pause",
            Key.Insert => "Insert",
            Key.Home => "Home",
            Key.End => "End",
            _ => "",
        };
    }
}
