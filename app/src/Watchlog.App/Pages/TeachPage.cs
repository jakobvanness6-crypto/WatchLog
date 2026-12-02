using System.Windows;
using System.Windows.Controls;

namespace Watchlog.App.Pages;

/// <summary>
/// Teach: every spot Watchlog clicks, whether it's taught on this PC, shared by the team or missing,
/// with a Teach button for each. One place instead of two tray menus.
/// </summary>
public sealed class TeachPage : IPage
{
    public event EventHandler? Changed { add { } remove { } }

    public UIElement Build(AppData d, MainWindow window)
    {
        var page = new StackPanel { MaxWidth = 820, HorizontalAlignment = HorizontalAlignment.Left };
        page.Children.Add(Ui.Header("Teach", "Watchlog clicks for you in Alert Grid and iTrak. Each spot is taught once on each PC (or once for the team, if you share it). Nothing here is needed unless you use that feature."));

        var list = new StackPanel();
        bool first = true;
        void Row(string title, string state, string what, params (string Label, Action Run)[] buttons)
        {
            if (!first)
                list.Children.Add(Ui.Divider());
            first = false;
            var row = new DockPanel();
            var bar = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            foreach (var (label, run) in buttons)
                bar.Children.Add(Ui.MakeButton(label, (_, _) => run(), on: state == "missing" && label.StartsWith("Teach", StringComparison.Ordinal)));
            DockPanel.SetDock(bar, Dock.Right);
            row.Children.Add(bar);
            var text = new StackPanel();
            var head = new StackPanel { Orientation = Orientation.Horizontal };
            head.Children.Add(Ui.Text(title, 14, FontWeights.SemiBold, wrap: false));
            var (word, brush) = state switch
            {
                "here" => ("taught on this PC", "Accent"),
                "team" => ("shared by the team", "Accent"),
                "missing" => ("not taught", "Amber"),
                _ => ("", "TextDim"),
            };
            if (word != "")
            {
                var s = Ui.Text(word, 12.5, FontWeights.SemiBold, brush, wrap: false);
                s.Margin = new Thickness(12, 2, 0, 0);
                head.Children.Add(s);
            }
            text.Children.Add(head);
            text.Children.Add(Ui.Text(what, 12.5, brush: "TextDim"));
            row.Children.Add(text);
            list.Children.Add(row);
        }

        var ag = AlertGrid.Taught();
        Row("Alert Grid clear", ag == "" ? "missing" : ag, "Clears every alert in Alert Grid with the click steps you show it once. Open Alert Grid with an alert in the list first.",
            ("Teach", AlertGrid.TeachClicks), ("Share with the team", AlertGrid.ShareSetup));

        ITrak.LoadClicks(out var isrc);
        Row("iTrak: new daily log click", isrc == "" ? "missing" : isrc, "The button that opens a new daily log. Needed for every code word that fills the daily log.",
            ("Teach", ITrak.TeachClick), ("Share with the team", ITrak.ShareSetup));

        var f = ITrak.LoadFields();
        Row("iTrak: daily log fields", f is null ? "missing" : "here", "Location, Topic, Reference and Synopsis, plus the End Time Now button. Open a new daily log first.",
            ("Teach", ITrak.TeachFields));
        Row("iTrak: Save button", f is null ? "" : f.ContainsKey("SaveX") ? "here" : "missing", "Only used when Save after fill is on (tray > iTrak). Open a new daily log first.",
            ("Teach", ITrak.TeachSave));
        Row("iTrak: audit window", Audit.IsTaught() ? "here" : "missing", "The boxes of the Audit window, for the ;audit code word. Open the Audit window first.",
            ("Teach", ITrak.TeachAudit), ("Teach the Start spot", ITrak.TeachAuditStart));
        Row("iTrak: incident report", "", "The spots in the incident report window. Open an incident report first.",
            ("Teach", ITrak.TeachIncident));
        page.Children.Add(Ui.Section("Spots", list));
        page.Children.Add(Ui.Text("Spots shared through the team folder only work on screens with the same scaling. Team setup shows this PC's.", 12.5, brush: "TextDim"));
        return page;
    }
}
