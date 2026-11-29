using System.Windows;
using System.Windows.Controls;
using Watchlog.Core;

namespace Watchlog.App.Pages;

/// <summary>Time saved: all time, this shift, today, 7 and 30 days, and the last 14 days as bars.</summary>
public sealed class TimeSavedPage : IPage
{
    public event EventHandler? Changed { add { } remove { } }

    public UIElement Build(AppData d, MainWindow window)
    {
        var s = d.Saved;
        var page = new StackPanel();
        page.Children.Add(Ui.Header("Time saved",
            $"Keystrokes at 40 words a minute (200 a minute) and {SecondsText(d.SecondsPerClick)} per click, the same count as Watchlog's Time saved."));

        // All time, big
        var all = s.Total();
        var hero = new Grid();
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var left = new StackPanel();
        left.Children.Add(Ui.Text("All time", 13, brush: "TextDim"));
        left.Children.Add(Ui.Text(TimeMath.Describe(d.Minutes(all)), 34, FontWeights.SemiBold));
        left.Children.Add(Ui.Text(s.First is { } f ? $"since {f:MMMM d, yyyy}, {s.Days.Count} days counted" : "Nothing counted yet", 13, brush: "TextDim"));
        hero.Children.Add(left);
        var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        AddFact(right, "Keystrokes saved", TimeMath.Commas(all.Keys));
        AddFact(right, "Clicks done for you", TimeMath.Commas(all.Clicks));
        AddFact(right, "Logs", TimeMath.Commas(all.Logs));
        AddFact(right, "Logins and stamps", TimeMath.Commas(all.Logins + all.Stamps));
        AddFact(right, "Autocorrect words", TimeMath.Commas(all.AutoWords));
        Grid.SetColumn(right, 1);
        hero.Children.Add(right);
        page.Children.Add(Ui.Card(hero, 24));

        var shift = s.CurrentShift(d.Now);
        var today = s.Total(d.Today, d.Today);
        var week = s.Total(d.Today.AddDays(-6), d.Today);
        var month = s.Total(d.Today.AddDays(-29), d.Today);
        page.Children.Add(Ui.Row(
            Ui.Tile("", "This shift", TimeMath.Short(d.Minutes(shift)), TimeMath.Commas(shift.Keys) + " keystrokes", "Amber"),
            Ui.Tile("\uE8BF", "Today", TimeMath.Short(d.Minutes(today)), TimeMath.Commas(today.Keys) + " keystrokes"),
            Ui.Tile("\uE8C0", "Last 7 days", TimeMath.Short(d.Minutes(week)), TimeMath.Commas(week.Keys) + " keystrokes"),
            Ui.Tile("", "Last 30 days", TimeMath.Short(d.Minutes(month)), TimeMath.Commas(month.Keys) + " keystrokes")));

        page.Children.Add(Ui.Section("The last 14 days", Chart(d), "minutes saved each day"));
        return page;
    }

    private static string SecondsText(double v) =>
        v == 0.5 ? "half a second" : v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + (v == 1 ? " second" : " seconds");

    private static void AddFact(Panel p, string label, string value)
    {
        var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
        var v = Ui.Text(value, 14, FontWeights.SemiBold, wrap: false);
        DockPanel.SetDock(v, Dock.Right);
        row.Children.Add(v);
        row.Children.Add(Ui.Text(label, 14, brush: "TextDim", wrap: false));
        p.Children.Add(row);
    }

    /// <summary>One bar per day, today on the right. Days with nothing get an empty bar.</summary>
    private static UIElement Chart(AppData d)
    {
        const double barArea = 150;
        var days = Enumerable.Range(0, 14).Select(i => d.Today.AddDays(i - 13)).ToList();
        var mins = days.Select(day => d.Minutes(d.Saved.Total(day, day))).ToList();
        var max = Math.Max(1, mins.Max());

        var g = new Grid();
        foreach (var _ in days)
            g.ColumnDefinitions.Add(new ColumnDefinition());
        for (int i = 0; i < days.Count; i++)
        {
            var col = new StackPanel { Margin = new Thickness(4, 0, 4, 0) };
            var value = Ui.Text(mins[i] >= 0.5 ? Math.Round(mins[i]).ToString("0") : "", 11.5, brush: "TextDim", wrap: false);
            value.HorizontalAlignment = HorizontalAlignment.Center;
            col.Children.Add(value);
            var holder = new Grid { Height = barArea, Margin = new Thickness(0, 4, 0, 6) };
            var bar = new Border
            {
                Height = Math.Max(3, barArea * mins[i] / max),
                VerticalAlignment = VerticalAlignment.Bottom,
                CornerRadius = new CornerRadius(5, 5, 2, 2),
                MaxWidth = 34,
            };
            bar.SetResourceReference(Border.BackgroundProperty, mins[i] > 0 ? (i == days.Count - 1 ? "Amber" : "Accent") : "SurfaceAlt");
            bar.ToolTip = $"{days[i]:dddd MMM d}: {TimeMath.Describe(mins[i])}";
            holder.Children.Add(bar);
            col.Children.Add(holder);
            var label = Ui.Text(days[i].ToString("ddd"), 11.5, brush: "TextDim", wrap: false);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            col.Children.Add(label);
            var date = Ui.Text(days[i].Day.ToString(), 11.5, brush: "TextDim", wrap: false);
            date.HorizontalAlignment = HorizontalAlignment.Center;
            col.Children.Add(date);
            Grid.SetColumn(col, i);
            g.Children.Add(col);
        }
        return g;
    }
}
