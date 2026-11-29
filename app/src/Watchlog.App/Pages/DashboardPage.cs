using System.Windows;
using System.Windows.Controls;
using Watchlog.Core;

namespace Watchlog.App.Pages;

/// <summary>Shift dashboard: this shift, the last 7 days or the last 30 days, logs by type.
/// Numbers and log type names only, never log text (same as Watchlog's dashboard).</summary>
public sealed class DashboardPage : IPage
{
    private enum Span { Shift, Week, Month }
    private Span _span = Span.Shift;

    public event EventHandler? Changed;

    public UIElement Build(AppData d, MainWindow window)
    {
        var s = d.Saved;
        var page = new StackPanel();

        var head = new DockPanel();
        var pills = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 6, 0, 0) };
        pills.Children.Add(Pill("This shift", Span.Shift));
        pills.Children.Add(Pill("Last 7 days", Span.Week));
        pills.Children.Add(Pill("Last 30 days", Span.Month));
        DockPanel.SetDock(pills, Dock.Right);
        head.Children.Add(pills);

        IReadOnlyList<ItemCount> items;
        Counts totals;
        string subtitle;
        switch (_span)
        {
            case Span.Week:
                items = s.ItemsBetween(d.Today.AddDays(-6), d.Today);
                totals = s.Total(d.Today.AddDays(-6), d.Today);
                subtitle = $"{d.Today.AddDays(-6):MMM d} to {d.Today:MMM d}";
                break;
            case Span.Month:
                items = s.ItemsBetween(d.Today.AddDays(-29), d.Today);
                totals = s.Total(d.Today.AddDays(-29), d.Today);
                subtitle = $"{d.Today.AddDays(-29):MMM d} to {d.Today:MMM d}";
                break;
            default:
                items = s.CurrentShiftItems(d.Now);
                totals = s.CurrentShift(d.Now);
                subtitle = s.ShiftActive(d.Now) && s.ShiftStart is { } st
                    ? $"Shift going since {st:HH:mm} ({FormatLength(d.Now - st)})"
                    : "No shift going right now";
                break;
        }
        head.Children.Add(Ui.Header("Shift dashboard", subtitle));
        page.Children.Add(head);

        var logs = items.Where(i => i.Kind == ItemKind.Log).ToList();
        var alerts = items.Where(i => i.Kind == ItemKind.Alert).Sum(i => i.Times);
        var other = items.Where(i => i.Kind == ItemKind.Other).ToList();
        page.Children.Add(Ui.Row(
            Ui.Tile("", "Logs", TimeMath.Commas(logs.Sum(i => i.Times)), logs.Count + " kinds"),
            Ui.Tile("", "Alert clears", TimeMath.Commas(alerts), "each Clear all counts once"),
            Ui.Tile("", "Logins, stamps, switches", TimeMath.Commas(other.Sum(i => i.Times))),
            Ui.Tile("", "Time saved", TimeMath.Short(d.Minutes(totals)), TimeMath.Commas(totals.Keys) + " keystrokes", "Amber")));

        page.Children.Add(Ui.Section("Logs by type", Table(d, logs, _span == Span.Shift ? s.ShiftTimes : null),
            logs.Count == 0 ? null : "most done first"));
        if (other.Count > 0 || alerts > 0)
            page.Children.Add(Ui.Section("Everything else", Table(d, items.Where(i => i.Kind != ItemKind.Log).ToList(), null)));
        return page;
    }

    private Button Pill(string text, Span span) =>
        Ui.MakeButton(text, (_, _) =>
        {
            _span = span;
            Changed?.Invoke(this, EventArgs.Empty);
        }, _span == span);

    private static string FormatLength(TimeSpan t) =>
        t.TotalHours >= 1 ? $"{(int)t.TotalHours} h {t.Minutes} min" : $"{t.Minutes} min";

    private static UIElement Table(AppData d, IReadOnlyList<ItemCount> items, Dictionary<string, LogTiming>? times)
    {
        var panel = new StackPanel();
        if (items.Count == 0)
        {
            panel.Children.Add(Ui.Empty("Nothing yet."));
            return panel;
        }
        var max = Math.Max(1, items.Max(i => i.Times));
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2.2, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        if (times is not null)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });

        void Add(UIElement e, int row, int col)
        {
            Grid.SetRow(e, row);
            Grid.SetColumn(e, col);
            grid.Children.Add(e);
        }

        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Add(Ui.Text("Type", 12, brush: "TextDim"), 0, 0);
        Add(Right(Ui.Text("Times", 12, brush: "TextDim")), 0, 2);
        Add(Right(Ui.Text("Time saved", 12, brush: "TextDim")), 0, 3);
        if (times is not null)
            Add(Right(Ui.Text("Avg. to fill", 12, brush: "TextDim")), 0, 4);

        for (int i = 0; i < items.Count; i++)
        {
            int r = i + 1;
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38) });
            var it = items[i];
            var name = Ui.Text(it.Name, 14, wrap: false);
            name.VerticalAlignment = VerticalAlignment.Center;
            name.Margin = new Thickness(0, 0, 12, 0);
            Add(name, r, 0);
            Add(Ui.Bar((double)it.Times / max), r, 1);
            Add(Right(Ui.Text(TimeMath.Commas(it.Times), 14, FontWeights.SemiBold)), r, 2);
            Add(Right(Ui.Text(TimeMath.Short(d.Minutes(it)), 14, brush: "TextDim")), r, 3);
            if (times is not null)
            {
                var avg = times.TryGetValue(it.Name, out var t) && t.Times > 0 ? $"{t.AverageSeconds:0} s" : "";
                Add(Right(Ui.Text(avg, 14, brush: "TextDim")), r, 4);
            }
        }
        panel.Children.Add(grid);
        return panel;
    }

    private static TextBlock Right(TextBlock t)
    {
        t.HorizontalAlignment = HorizontalAlignment.Right;
        t.VerticalAlignment = VerticalAlignment.Center;
        t.TextWrapping = TextWrapping.NoWrap;
        return t;
    }
}
