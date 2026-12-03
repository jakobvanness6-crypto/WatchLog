using System.Windows;
using System.Windows.Controls;

namespace Watchlog.App;

/// <summary>
/// The two-minute tutorial (ShowTutorial in Watchlog.ahk): welcome, logins, a quick entry, a form,
/// finding a code, handy keys. Nothing done here goes in the shift journal or time saved.
/// The typing steps need typed code words taken over by this app (the button on the left).
/// </summary>
internal static class Tutorial
{
    public static bool Open { get; private set; }

    private sealed record Step(string Head, string Body, bool Practice = false, bool Logins = false, bool Start = false, string Check = "", string Done = "", bool Features = false);

    /// <summary>The handy keys as they are on this PC (a key someone changed shows as changed).</summary>
    private static string Keys()
    {
        var lines = new (string Id, string What)[]
        {
            ("home", "the Watchlog window"), ("find", "find a template (quick picker)"), ("callpad", "the call pad"),
            ("cheat", "cheat sheet of every code"), ("start", "start of shift (opens your work programs)"), ("alertclear", "clear the Alert Grid alerts"), ("journal", "this shift's journal"),
        };
        return string.Join("\n", lines.Select(l => (Hotkeys.LabelOf(l.Id), l.What)).Where(l => l.Item1 != "").Select(l => l.Item1 + "   " + l.What));
    }

    public static void Show(MainWindow main, bool first = false)
    {
        if (Open)
            return;
        var steps = new[]
        {
            new Step("Welcome to Watchlog", "Watchlog types your standard log entries for you.\n\nYou type a short code that starts with a semicolon, like ;interior, and the whole entry appears. Codes that need details open a small form first.\n\nThis takes about two minutes. Nothing you do here is saved to your shift journal."),
            new Step("Your logins", "Watchlog can also type your usernames and passwords. Each login has its own code, like ;me, and can be locked to the program it belongs to, so it never types a password anywhere else.\n\nPasswords are kept in Windows Credential Manager on this PC, never in a file.\n\nAdd your logins now, or skip this and do it later: Logins on the left.", Logins: true),
            new Step("Try a quick entry", "Click in the box below and type:   ;interior\n\nThe whole line appears the moment you finish typing the code. There's no Enter to press.", Practice: true, Check: "interior door check", Done: "That's a quick entry. Most codes work like that."),
            new Step("Try a form", "Some entries need details. Click in the box and type:   ;evict\n\nA form opens. Tab moves between the boxes, Enter inserts the entry, Esc cancels. The preview at the bottom shows how it will look.", Practice: true, Check: "Trespass", Done: "That's a form. The log is ready to paste into iTrak."),
            new Step("Finding a code", "Can't remember a code? Press the find key (Ctrl+Alt+Space), type any word (like jackpot or audit) and pick the template from the list. Enter inserts it.\n\nTry it in the box below.\n\nCtrl+Alt+H shows every code on one page.", Practice: true),
            new Step("What should Watchlog do on this PC?", "These are optional, and you can change them any time in Settings or from the tray icon.", Features: true),
            new Step("Handy keys, and you're set", "" + Keys() + "\n\nOr click the Watchlog icon by the clock: it opens the home window. Right-click it for the menu.", Start: true),
        };
        int i = 0;
        var win = new Window
        {
            Title = "Watchlog tutorial", Width = 640, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI"),
        };
        win.SetResourceReference(Window.BackgroundProperty, "Surface");
        var p = new StackPanel { Margin = new Thickness(22) };
        var head = Ui.Text("", 20, FontWeights.SemiBold);
        var body = Ui.Text("", 14);
        body.Margin = new Thickness(0, 8, 0, 10);
        body.MinHeight = 130;
        var note = Ui.Text(KeyHook.On ? "" : FirstRun.OldWatchlog ? "The typing steps need typed code words taken over: click Take over typed code words on the left first, then try again." : "The typing steps need typed code words on: click Turn typed code words on at the bottom left first, then try again.", 12.5, brush: "Amber");
        var practice = Ui.Input("", multiLine: true);
        var ok = Ui.Text("", 13.5, brush: "Accent");
        var start = Ui.Check("Start Watchlog when Windows starts", Startup.IsOn());
        var capsBox = Ui.Check("Caps Lock guard: a plain Caps Lock press can't turn it on by accident (Shift+Caps Lock does)", CapsGuard.On);
        var clockBox = Ui.Check("Show a clock at the bottom left of the taskbar", Taskbar.ClockWanted);
        var prevBox = Ui.Check("Hide the taskbar window previews", Taskbar.PreviewsWanted);
        bool capsWas = CapsGuard.On, clockWas = Taskbar.ClockWanted, prevWas = Taskbar.PreviewsWanted, featSeen = false;
        var feat = new StackPanel { Visibility = Visibility.Collapsed };
        foreach (var c in new[] { capsBox, clockBox, prevBox })
            feat.Children.Add(c);
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        Button back = null!, next = null!, logins = null!;
        back = Ui.MakeButton("Back", (_, _) => Go(-1));
        next = Ui.MakeButton("Next", (_, _) => Go(1), on: true);
        logins = Ui.MakeButton("Add logins...", (_, _) => { Finish(false); main.GoTo("logins"); });
        var close = Ui.MakeButton("Close", (_, _) => Finish(true));
        foreach (var b in new[] { back, next, logins, close })
            bar.Children.Add(b);
        foreach (var el in new UIElement[] { head, body, note, practice, ok, feat, start, bar })
            p.Children.Add(el);
        win.Content = p;

        void Render()
        {
            var s = steps[i];
            head.Text = s.Head;
            body.Text = s.Body;
            ok.Text = "";
            practice.Visibility = s.Practice ? Visibility.Visible : Visibility.Collapsed;
            note.Visibility = s.Practice && !KeyHook.On ? Visibility.Visible : Visibility.Collapsed;
            start.Visibility = s.Start ? Visibility.Visible : Visibility.Collapsed;
            feat.Visibility = s.Features ? Visibility.Visible : Visibility.Collapsed;
            if (s.Features)
                featSeen = true;
            logins.Visibility = s.Logins ? Visibility.Visible : Visibility.Collapsed;
            back.IsEnabled = i > 0;
            next.Content = i == steps.Length - 1 ? "Finish" : "Next";
            win.Title = $"Watchlog tutorial  ({i + 1} of {steps.Length})";
            if (s.Practice)
            {
                practice.Text = "";
                practice.Focus();
            }
        }

        void Go(int d)
        {
            if (d > 0 && i == steps.Length - 1)
            {
                Finish(true);
                return;
            }
            if (i + d < 0)
                return;
            i += d;
            Render();
        }

        void Finish(bool setStartup)
        {
            if (setStartup && start.Visibility == Visibility.Visible && (start.IsChecked == true) != Startup.IsOn())
                Startup.Set(start.IsChecked == true);
            if (setStartup && featSeen)
            {
                if ((capsBox.IsChecked == true) != capsWas)
                    CapsGuard.Set(capsBox.IsChecked == true);
                if ((clockBox.IsChecked == true) != clockWas)
                    Taskbar.SetClock(clockBox.IsChecked == true);
                if ((prevBox.IsChecked == true) != prevWas)
                    Taskbar.SetPreviews(prevBox.IsChecked == true);
            }
            Open = false;
            win.Close();
            if (first)
                Hands.Activity("Tutorial finished on this PC");
        }

        practice.TextChanged += (_, _) =>
        {
            var s = steps[i];
            if (s.Check != "" && practice.Text.Contains(s.Check, StringComparison.OrdinalIgnoreCase))
                ok.Text = "✓  " + s.Done;
        };
        win.Closed += (_, _) => Open = false;
        Open = true;
        Render();
        win.Show();
    }
}
