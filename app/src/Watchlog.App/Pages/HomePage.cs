using System.IO;
using System.Windows;
using System.Windows.Controls;
using Watchlog.Core;

namespace Watchlog.App.Pages;

/// <summary>Home: this shift at a glance, time saved, and the last logs.</summary>
public sealed class HomePage : IPage
{
    public event EventHandler? Changed { add { } remove { } }

    public UIElement Build(AppData d, MainWindow window)
    {
        var page = new StackPanel();
        page.Children.Add(Ui.Header(Ui.GoodPart(d.Now), d.Now.ToString("dddd, MMMM d")));

        // no code words at all: say it loudly, with the two ways out
        var (words, problem) = Safety.State(d);
        if (words == 0)
        {
            var warn = new StackPanel();
            warn.Children.Add(Ui.Text("No code words are loaded. " + problem, 14, FontWeights.SemiBold));
            warn.Children.Add(Ui.Text("Typed code words, the quick picker and the call pad have nothing to work with until this is fixed.", 13, brush: "TextDim"));
            var wbar = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            wbar.Children.Add(Ui.MakeButton("Restore from a backup...", (_, _) => { Backups.Restore(); window.Refresh(); }, on: true));
            wbar.Children.Add(Ui.MakeButton("Use the built-in templates", (_, _) =>
            {
                if (Msg.Show("Put the templates built into Watchlog in place?\n\nThe current templates.txt (if there is one) is kept beside it with the date in its name.",
                        "Watchlog", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                    return;
                Toast.Show(Safety.UseBuiltIn() ? "Built-in templates put in place." : "Couldn't put them in place; see the activity log.", 3000);
                window.Refresh();
            }));
            warn.Children.Add(wbar);
            var box = Ui.Card(warn, 18, 18);
            box.BorderThickness = new Thickness(3, 1, 1, 1);
            box.SetResourceReference(Border.BorderBrushProperty, "Amber");
            page.Children.Add(box);
        }

        // what's still to set up on this PC (hide it once it's not wanted)
        AddSetupCard(page, d, window);

        if (d.Saved.First is null)
        {
            // nothing counted yet on this PC: a short start for a new operator
            var getStarted = new StackPanel();
            foreach (var line in new[]
            {
                "Type a code word like ;interior in any program and the whole log appears. Codes that need details open a small form first.",
                "Can't remember a code? Press " + Hotkeys.LabelOf("find") + " (the quick picker) and type any word, like jackpot or audit.",
                "Add your logins on the Logins page, and teach the Alert Grid and iTrak clicks once on the Teach page if you use them.",
            })
            {
                var t = Ui.Text("•  " + line, 14);
                t.Margin = new Thickness(0, 0, 0, 8);
                getStarted.Children.Add(t);
            }
            var bar = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            bar.Children.Add(Ui.MakeButton("Take the two-minute tutorial", (_, _) => Tutorial.Show(window), on: true));
            bar.Children.Add(Ui.MakeButton("Add my logins", (_, _) => window.GoTo("logins")));
            bar.Children.Add(Ui.MakeButton("Team setup", (_, _) => window.GoTo("team")));
            getStarted.Children.Add(bar);
            page.Children.Add(Ui.Section("Getting started", getStarted));
        }

        var saved = d.Saved;
        var active = saved.ShiftActive(d.Now);
        var shift = saved.CurrentShift(d.Now);
        var items = saved.CurrentShiftItems(d.Now);
        long alertClears = items.Where(i => i.Kind == ItemKind.Alert).Sum(i => i.Times);

        var shiftNote = active && saved.ShiftStart is { } start
            ? "Going since " + start.ToString("HH:mm")
            : "No shift going. It starts with your first log.";
        page.Children.Add(Ui.Text("This shift", 15, FontWeights.SemiBold));
        var note = Ui.Text(shiftNote, 13, brush: "TextDim");
        note.Margin = new Thickness(0, 2, 0, 12);
        page.Children.Add(note);
        page.Children.Add(Ui.Row(
            Ui.Tile("", "Logs", TimeMath.Commas(shift.Logs)),
            Ui.Tile("", "Alert clears", TimeMath.Commas(alertClears)),
            Ui.Tile("", "Logins", TimeMath.Commas(shift.Logins)),
            Ui.Tile("", "Time saved", TimeMath.Short(d.Minutes(shift)), accent: "Amber")));

        var week = saved.Total(d.Today.AddDays(-6), d.Today);
        var all = saved.Total();
        var today = saved.Total(d.Today, d.Today);
        page.Children.Add(Ui.Text("Time saved", 15, FontWeights.SemiBold));
        var gap = new Border { Height = 12 };
        page.Children.Add(gap);
        page.Children.Add(Ui.Row(
            Ui.Tile("\uE8BF", "Today", TimeMath.Short(d.Minutes(today)), TimeMath.Commas(today.Logs) + " logs"),
            Ui.Tile("\uE8C0", "Last 7 days", TimeMath.Short(d.Minutes(week)), TimeMath.Commas(week.Logs) + " logs"),
            Ui.Tile("", "All time", TimeMath.Short(d.Minutes(all)),
                saved.First is { } f ? "since " + f.ToString("MMM d, yyyy") : "nothing counted yet", "Amber")));

        // The last logs of the latest shift (titles and times only)
        var list = new StackPanel();
        var files = Journal.FindFiles(d.Paths.JournalFolders, 3);
        var last = files.Select(f => Journal.Load(f).LastOrDefault(s => s.Entries.Count > 0)).FirstOrDefault(s => s is not null);
        if (last is null)
        {
            list.Children.Add(Ui.Empty("No logs in the shift journal yet."));
        }
        else
        {
            var recent = last.Entries.TakeLast(6).Reverse().ToList();
            for (int i = 0; i < recent.Count; i++)
            {
                if (i > 0)
                    list.Children.Add(Ui.Divider());
                var row = new DockPanel();
                var time = Ui.Text(recent[i].Time, 13, FontWeights.SemiBold, "Accent", wrap: false);
                time.Width = 56;
                row.Children.Add(time);
                DockPanel.SetDock(time, Dock.Left);
                if (recent[i].Keys is { } k)
                {
                    var keys = Ui.Text(TimeMath.Commas(k) + " keystrokes saved", 12, brush: "TextDim", wrap: false);
                    DockPanel.SetDock(keys, Dock.Right);
                    row.Children.Add(keys);
                }
                row.Children.Add(Ui.Text(recent[i].Title, 14, wrap: false));
                list.Children.Add(row);
            }
        }
        page.Children.Add(Ui.Section("Latest logs", list, last is null ? null : "Shift started " + last.Started));
        return page;
    }

    /// <summary>"Set up this PC": the spots, logins and extras not done yet, each with a button. Hide this puts it away.</summary>
    private static void AddSetupCard(StackPanel page, AppData d, MainWindow window)
    {
        var ini = WinIniStore.Instance;
        var lu = System.IO.Path.Combine(d.Paths.Data, "last used.ini");
        if (ini.Read(lu, "Setup", "Hidden", "") == "1")
            return;
        var items = new List<(string Text, string Button, Action Run)>();
        if (Logins.All().Count == 0)
            items.Add(("Add your logins (usernames and passwords stay on this PC).", "Add logins", () => window.GoTo("logins")));
        if (AlertGrid.Taught() == "")
            items.Add(("Teach Alert Grid how to clear (skip it if you don't use Alert Grid).", "Teach", AlertGrid.TeachClicks));
        ITrak.LoadClicks(out var src);
        if (src == "")
            items.Add(("Teach iTrak the New daily log button, for code words that fill the daily log.", "Teach", ITrak.TeachClick));
        if (ITrak.LoadFields() is null)
            items.Add(("Teach iTrak the daily log fields.", "Teach", ITrak.TeachFields));
        if (!Install.IsInstalledCopy && !Install.Installed)
            items.Add(("Install Watchlog on this PC (Start menu entry, easy to remove).", "Install", () => Install.Run(askStartup: true)));
        if (items.Count == 0)
            return;
        var s = new StackPanel();
        for (int i = 0; i < items.Count; i++)
        {
            if (i > 0)
                s.Children.Add(Ui.Divider());
            var row = new DockPanel();
            var (text, button, run) = items[i];
            var b = Ui.MakeButton(button, (_, _) => run());
            b.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(b, Dock.Right);
            row.Children.Add(b);
            row.Children.Add(Ui.Text(text, 14));
            s.Children.Add(row);
        }
        var hide = Ui.MakeButton("Hide this", (_, _) =>
        {
            ini.Write(lu, "Setup", "Hidden", "1");
            window.Refresh();
        });
        hide.Margin = new Thickness(0, 12, 0, 0);
        hide.HorizontalAlignment = HorizontalAlignment.Left;
        s.Children.Add(hide);
        page.Children.Add(Ui.Section("Set up this PC", s, items.Count + " to do"));
    }
}
