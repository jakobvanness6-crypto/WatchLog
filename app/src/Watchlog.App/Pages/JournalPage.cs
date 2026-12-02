using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Watchlog.Core;

namespace Watchlog.App.Pages;

/// <summary>Shift journal: every shift on the left, its logs on the right, with a search box.
/// Reads Documents\Shift Journal (and this PC's backup folder); never changes it.</summary>
public sealed class JournalPage : IPage
{
    private string? _selectedKey;
    private string _search = "";

    public bool Scrolls => false;
    public bool AutoRefresh => false;
    public event EventHandler? Changed { add { } remove { } }

    private sealed record ShiftRow(string Key, JournalShift Shift, string Day);

    public UIElement Build(AppData d, MainWindow window)
    {
        var rows = new List<ShiftRow>();
        foreach (var file in Journal.FindFiles(d.Paths.JournalFolders))
        {
            var day = Path.GetFileNameWithoutExtension(file);
            var shifts = Journal.Load(file);
            for (int i = shifts.Count - 1; i >= 0; i--)
                rows.Add(new ShiftRow(day + "#" + i, shifts[i], day));
        }

        var root = new DockPanel();
        var header = Ui.Header("Shift journal", rows.Count == 0
            ? "Every log you insert is saved here by Watchlog."
            : $"{rows.Count} shifts, newest first. Read only: edit logs in Watchlog's journal (Ctrl+Alt+J).");
        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);

        if (rows.Count == 0)
        {
            root.Children.Add(Ui.Card(Ui.Empty("No shift journal found in " + string.Join(" or ", d.Paths.JournalFolders) + ".")));
            return root;
        }

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(290) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        root.Children.Add(grid);

        // Left: the shifts
        var list = new ListBox { BorderThickness = new Thickness(0), Background = null, Padding = new Thickness(6) };
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        foreach (var r in rows)
        {
            var s = new StackPanel { Margin = new Thickness(6, 6, 6, 6) };
            var date = DateOnly.TryParse(r.Day, System.Globalization.CultureInfo.InvariantCulture, out var dd) ? dd.ToString("ddd MMM d, yyyy") : r.Day;
            s.Children.Add(Ui.Text(date, 14, FontWeights.SemiBold, wrap: false));
            var started = r.Shift.Started.Contains("  ") ? r.Shift.Started[(r.Shift.Started.LastIndexOf("  ", StringComparison.Ordinal) + 2)..] : "";
            var when = (started != "" ? started : "") + (r.Shift.Ended ? " to " + r.Shift.EndedAt : started != "" ? ", still going" : "");
            var line = $"{r.Shift.Entries.Count} logs" + (when != "" ? "  ·  " + when : "") + (r.Shift.Pc != "" ? "  ·  " + r.Shift.Pc : "");
            s.Children.Add(Ui.Text(line, 12, brush: "TextDim", wrap: false));
            list.Items.Add(new ListBoxItem { Content = s, Tag = r, Padding = new Thickness(4) });
        }
        var listCard = Ui.Card(list, 6, 0);
        Grid.SetColumn(listCard, 0);
        grid.Children.Add(listCard);

        // Right: search + the logs
        var right = new DockPanel();
        Grid.SetColumn(right, 2);
        grid.Children.Add(right);

        var searchBox = new TextBox { Text = _search, FontSize = 14, Padding = new Thickness(10, 7, 10, 7), BorderThickness = new Thickness(1) };
        searchBox.SetResourceReference(Control.BackgroundProperty, "Surface");
        searchBox.SetResourceReference(Control.ForegroundProperty, "Text");
        searchBox.SetResourceReference(Control.BorderBrushProperty, "Border");
        searchBox.SetResourceReference(TextBox.CaretBrushProperty, "Text");
        var searchHint = Ui.Text("Search this shift", 14, brush: "TextDim", wrap: false);
        searchHint.Margin = new Thickness(12, 0, 0, 0);
        searchHint.VerticalAlignment = VerticalAlignment.Center;
        searchHint.IsHitTestVisible = false;
        searchHint.Visibility = _search == "" ? Visibility.Visible : Visibility.Collapsed;
        var searchHolder = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        searchHolder.Children.Add(searchBox);
        searchHolder.Children.Add(searchHint);
        DockPanel.SetDock(searchHolder, Dock.Top);
        right.Children.Add(searchHolder);

        var entriesScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        var entriesCard = Ui.Card(entriesScroll, 4, 0);
        right.Children.Add(entriesCard);

        void ShowShift()
        {
            if (list.SelectedItem is not ListBoxItem { Tag: ShiftRow row })
                return;
            _selectedKey = row.Key;
            entriesScroll.Content = Entries(row.Shift, _search);
            entriesScroll.ScrollToTop();
        }

        list.SelectionChanged += (_, _) => ShowShift();
        searchBox.TextChanged += (_, _) =>
        {
            _search = searchBox.Text;
            searchHint.Visibility = _search == "" ? Visibility.Visible : Visibility.Collapsed;
            ShowShift();
        };
        searchBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
                searchBox.Text = "";
        };

        var pick = list.Items.Cast<ListBoxItem>().FirstOrDefault(i => ((ShiftRow)i.Tag).Key == _selectedKey) ?? (ListBoxItem)list.Items[0];
        list.SelectedItem = pick;
        pick.Loaded += (_, _) => pick.BringIntoView();
        return root;
    }

    private static UIElement Entries(JournalShift shift, string search)
    {
        var panel = new StackPanel { Margin = new Thickness(16, 12, 16, 12) };
        var shown = shift.Entries
            .Where(e => search == "" || e.Title.Contains(search, StringComparison.OrdinalIgnoreCase) || e.Body.Contains(search, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var head = Ui.Text($"Shift started {shift.Started}" + (shift.Ended ? $", ended {shift.EndedAt}" : "")
            + (search != "" ? $"  ·  {shown.Count} of {shift.Entries.Count} match" : ""), 12.5, brush: "TextDim");
        head.Margin = new Thickness(0, 0, 0, 10);
        panel.Children.Add(head);
        if (shown.Count == 0)
            panel.Children.Add(Ui.Empty(search == "" ? "No logs in this shift." : "Nothing matches."));
        for (int i = 0; i < shown.Count; i++)
        {
            if (i > 0)
                panel.Children.Add(Ui.Divider());
            var e = shown[i];
            var row = new DockPanel();
            var time = Ui.Text(e.Time, 13.5, FontWeights.SemiBold, "Accent", wrap: false);
            time.Width = 58;
            time.VerticalAlignment = VerticalAlignment.Top;
            DockPanel.SetDock(time, Dock.Left);
            row.Children.Add(time);
            var body = new StackPanel();
            var titleLine = new DockPanel();
            if (e.Keys is { } k)
            {
                var keys = Ui.Text(TimeMath.Commas(k) + " keystrokes saved", 12, brush: "TextDim", wrap: false);
                DockPanel.SetDock(keys, Dock.Right);
                titleLine.Children.Add(keys);
            }
            titleLine.Children.Add(Ui.Text(e.Title, 14.5, FontWeights.SemiBold));
            body.Children.Add(titleLine);
            if (e.Body != "")
            {
                // Selectable, so a line can be copied
                var text = new TextBox
                {
                    Text = e.Body,
                    IsReadOnly = true,
                    BorderThickness = new Thickness(0),
                    Background = null,
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 13.5,
                    Margin = new Thickness(-2, 4, 0, 0),
                    Padding = new Thickness(0),
                };
                text.SetResourceReference(Control.ForegroundProperty, "Text");
                body.Children.Add(text);
            }
            row.Children.Add(body);
            panel.Children.Add(row);
        }
        return panel;
    }
}
