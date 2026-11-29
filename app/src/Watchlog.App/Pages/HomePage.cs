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

        if (!d.FoundWatchlog)
        {
            page.Children.Add(Ui.Section("Watchlog's files weren't found",
                Ui.Empty($"This preview reads the files your Watchlog keeps in {d.Paths.Home} and {d.Paths.Data}. " +
                         "Start Watchlog and do a log, then press F5.")));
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
}
