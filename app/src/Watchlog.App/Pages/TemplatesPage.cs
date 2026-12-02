using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Watchlog.Core;

namespace Watchlog.App.Pages;

/// <summary>
/// Templates: every code word with its wording, boxes and daily log fields,
/// the full daily logs and the shared lists, with a search box. Edit opens
/// the editor (TemplateEditor.cs); New adds one.
/// </summary>
public sealed partial class TemplatesPage : IPage
{
    private enum Show { All, CodeWords, FullLogs, Lists }
    private Show _show = Show.All;
    private string _search = "";
    private UIElement? _editor;
    private string? _message;
    private AppData? _data;
    private TemplateSet? _set;

    public bool AutoRefresh => false;
    public event EventHandler? Changed;

    [GeneratedRegex(@"\{([^{}]+)\}|%([\w-]+)%|\n")]
    private static partial Regex Pieces();

    public UIElement Build(AppData d, MainWindow window)
    {
        if (_editor is not null)
            return _editor;
        var set = TemplateParser.Load(d.Paths, d.Settings);
        _data = d;
        _set = set;
        var page = new StackPanel();

        var pills = new WrapPanel { Margin = new Thickness(0, -8, 0, 14) };
        pills.Children.Add(Pill("All", Show.All));
        pills.Children.Add(Pill($"Code words ({set.Templates.Count})", Show.CodeWords));
        pills.Children.Add(Pill($"Full daily logs ({set.FullLogs.Count})", Show.FullLogs));
        pills.Children.Add(Pill($"Lists ({set.Lists.Count})", Show.Lists));
        var sub = set.WordingVersion != "" ? $"Wording version {set.WordingVersion}  ·  from {Path.GetFileName(set.MainFile)}" : "From " + set.MainFile;
        page.Children.Add(Ui.Header("Templates", sub));
        page.Children.Add(pills);
        var adds = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };
        adds.Children.Add(Ui.MakeButton("+  New code word", (_, _) => Open(e => e.CodeWord(null), set.MainFile)));
        adds.Children.Add(Ui.MakeButton("+  New full daily log", (_, _) => Open(e => e.FullLog(null), set.MainFile)));
        adds.Children.Add(Ui.MakeButton("+  New list", (_, _) => Open(e => e.List(null), set.MainFile)));
        page.Children.Add(adds);
        if (_message is not null)
        {
            page.Children.Add(Ui.Note(_message));
            _message = null;
        }

        // Search
        var box = new TextBox { Text = _search, FontSize = 14, Padding = new Thickness(36, 8, 10, 8), BorderThickness = new Thickness(1) };
        box.SetResourceReference(Control.BackgroundProperty, "Surface");
        box.SetResourceReference(Control.ForegroundProperty, "Text");
        box.SetResourceReference(Control.BorderBrushProperty, "Border");
        box.SetResourceReference(TextBox.CaretBrushProperty, "Text");
        var icon = Ui.Icon("", 14, "TextDim");
        icon.Margin = new Thickness(12, 0, 0, 0);
        icon.IsHitTestVisible = false;
        var hint = Ui.Text("Search code words, wording, boxes, lists...", 14, brush: "TextDim", wrap: false);
        hint.Margin = new Thickness(38, 0, 0, 0);
        hint.VerticalAlignment = VerticalAlignment.Center;
        hint.IsHitTestVisible = false;
        hint.Visibility = _search == "" ? Visibility.Visible : Visibility.Collapsed;
        var holder = new Grid { Margin = new Thickness(0, 0, 0, 18) };
        holder.Children.Add(box);
        holder.Children.Add(icon);
        holder.Children.Add(hint);
        page.Children.Add(holder);

        if (set.Problems.Count > 0)
            page.Children.Add(Ui.Section("Lines Watchlog skips", Ui.Empty(string.Join("\n", set.Problems)), $"{set.Problems.Count}"));

        var results = new StackPanel();
        page.Children.Add(results);
        void Fill()
        {
            results.Children.Clear();
            Render(results, set, _search.Trim());
        }
        box.TextChanged += (_, _) =>
        {
            _search = box.Text;
            hint.Visibility = _search == "" ? Visibility.Visible : Visibility.Collapsed;
            Fill();
        };
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
                box.Text = "";
        };
        Fill();
        page.Loaded += (_, _) => Keyboard.Focus(box);
        return page;
    }

    private string FileFor(string source) =>
        source == "my-templates.txt" && _data is not null ? Path.Combine(_data.Paths.Home, "my-templates.txt") : _set?.MainFile ?? "";

    /// <summary>Opens one of the editing screens in place of the list.</summary>
    private void Open(Func<TemplateEditor, UIElement?> screen, string file)
    {
        if (_data is null || file == "")
            return;
        var editor = new TemplateEditor
        {
            FilePath = file,
            Data = _data,
            Done = message =>
            {
                _editor = null;
                _message = message;
                Changed?.Invoke(this, EventArgs.Empty);
            },
        };
        _editor = screen(editor);
        if (_editor is not null)
            Changed?.Invoke(this, EventArgs.Empty);
    }

    private static Button EditButton(Action click)
    {
        var b = new Button { Content = "Edit", Padding = new Thickness(12, 3, 12, 3), FontSize = 12, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        b.SetResourceReference(FrameworkElement.StyleProperty, "PlainButton");
        b.Click += (_, _) => click();
        return b;
    }

    private Button Pill(string text, Show show) =>
        Ui.MakeButton(text, (_, _) =>
        {
            _show = show;
            Changed?.Invoke(this, EventArgs.Empty);
        }, _show == show);

    private void Render(Panel results, TemplateSet set, string q)
    {
        bool Has(string s) => q == "" || s.Contains(q, StringComparison.OrdinalIgnoreCase);
        int shown = 0;

        if (_show is Show.All or Show.CodeWords)
        {
            var groups = set.Templates
                .Where(t => Has(t.Trigger) || Has(t.Title) || Has(t.Wording) || t.DailyLog.Any(Has) || t.Boxes.Any(b => Has(b.Name) || b.Options.Any(Has)))
                .GroupBy(t => t.Group == "" ? "Code words" : t.Group);
            foreach (var g in groups)
            {
                results.Children.Add(GroupTitle(g.Key, g.Count()));
                foreach (var t in g)
                {
                    results.Children.Add(TemplateCard(t));
                    shown++;
                }
            }
        }
        if (_show is Show.All or Show.FullLogs)
        {
            var logs = set.FullLogs.Where(f => Has(f.Name) || Has(f.Location) || Has(f.Topic) || Has(f.Reference) || Has(f.Synopsis)).ToList();
            if (logs.Count > 0)
            {
                results.Children.Add(GroupTitle("Full daily logs  (Ctrl+Alt+F)", logs.Count));
                foreach (var f in logs)
                {
                    results.Children.Add(FullLogCard(f));
                    shown++;
                }
            }
        }
        if (_show is Show.All or Show.Lists)
        {
            var lists = set.Lists.Where(l => Has(l.Name) || l.Items.Any(Has)).ToList();
            if (lists.Count > 0)
            {
                results.Children.Add(GroupTitle("Shared lists", lists.Count));
                foreach (var l in lists)
                {
                    results.Children.Add(ListCard(l));
                    shown++;
                }
            }
        }
        if (shown == 0)
            results.Children.Add(Ui.Card(Ui.Empty(q == "" ? "No templates found." : $"Nothing matches \"{q}\".")));
    }

    private static UIElement GroupTitle(string title, int count)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 8, 0, 10) };
        p.Children.Add(Ui.Text(title, 15, FontWeights.SemiBold, wrap: false));
        var c = Ui.Text("  " + count, 13, brush: "TextDim", wrap: false);
        c.VerticalAlignment = VerticalAlignment.Center;
        p.Children.Add(c);
        return p;
    }

    private static Border Chip(string text, string bg = "AccentSoft", string fg = "Accent", bool mono = false, double size = 12.5)
    {
        var t = Ui.Text(text, size, FontWeights.SemiBold, fg, wrap: false);
        if (mono)
            t.FontFamily = new FontFamily("Cascadia Mono, Consolas");
        var b = new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(7, 2, 7, 2), Child = t, Margin = new Thickness(0, 0, 6, 0) };
        b.SetResourceReference(Border.BackgroundProperty, bg);
        return b;
    }

    /// <summary>Wording with each {box} drawn as a chip and %list% named.</summary>
    public static TextBlock WordingView(string text, double size = 14)
    {
        var tb = Ui.Text("", size);
        tb.LineHeight = size * 1.75;
        int pos = 0;
        foreach (Match m in Pieces().Matches(text))
        {
            if (m.Index > pos)
                tb.Inlines.Add(new Run(text[pos..m.Index]));
            if (m.Value == "\n")
                tb.Inlines.Add(new LineBreak());
            else
            {
                string label;
                if (m.Groups[1].Success)
                {
                    var inner = m.Groups[1].Value;
                    int colon = inner.IndexOf(':');
                    label = (colon >= 0 ? inner[..colon] : inner).Trim().TrimEnd('?');
                }
                else
                {
                    label = m.Groups[2].Value + " (from the list)";
                }
                tb.Inlines.Add(new InlineUIContainer(Chip(label)) { BaselineAlignment = BaselineAlignment.Center });
            }
            pos = m.Index + m.Length;
        }
        if (pos < text.Length)
            tb.Inlines.Add(new Run(text[pos..]));
        return tb;
    }

    private Border TemplateCard(Template t)
    {
        var s = new StackPanel();

        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        var tags = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (t.IsForm)
            tags.Children.Add(Chip($"form, {t.Boxes.Count} box{(t.Boxes.Count == 1 ? "" : "es")}", "SurfaceAlt", "TextDim", size: 11.5));
        if (t.FillsDailyLog)
            tags.Children.Add(Chip("fills the daily log", "SurfaceAlt", "TextDim", size: 11.5));
        if (t.Repeat)
            tags.Children.Add(Chip("add another", "SurfaceAlt", "TextDim", size: 11.5));
        if (t.Source == "my-templates.txt")
            tags.Children.Add(Chip("my template", "SurfaceAlt", "Amber", size: 11.5));
        tags.Children.Add(EditButton(() => Open(e => e.CodeWord(t.Trigger), FileFor(t.Source))));
        DockPanel.SetDock(tags, Dock.Right);
        top.Children.Add(tags);
        var trig = Chip(t.Trigger, "Accent", "AccentText", mono: true, size: 13);
        trig.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(trig, Dock.Left);
        top.Children.Add(trig);
        var title = Ui.Text(t.Title, 15.5, FontWeights.SemiBold, wrap: false);
        title.Margin = new Thickness(6, 0, 0, 0);
        title.VerticalAlignment = VerticalAlignment.Center;
        top.Children.Add(title);
        s.Children.Add(top);

        s.Children.Add(WordingView(t.Wording));

        if (t.FillsDailyLog)
        {
            var g = new Grid { Margin = new Thickness(0, 14, 0, 0) };
            var names = new[] { "Location", "Topic", "Reference" };
            for (int i = 0; i < 3; i++)
            {
                g.ColumnDefinitions.Add(new ColumnDefinition());
                var cell = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
                cell.Children.Add(Ui.Text(names[i], 11.5, brush: "TextDim", wrap: false));
                var v = t.DailyLog[i];
                cell.Children.Add(v == "" ? Ui.Text("(empty)", 13.5, brush: "TextDim") : WordingView(v, 13.5));
                Grid.SetColumn(cell, i);
                g.Children.Add(cell);
            }
            var extra = t.DailyLog.Skip(3).Select(x => x.ToLowerInvariant() switch
            {
                "end" => "clicks End Time Now",
                "new" => "always a new daily log",
                _ => x,
            }).ToList();
            var wrapper = new StackPanel();
            wrapper.Children.Add(g);
            if (extra.Count > 0)
            {
                var e = Ui.Text("Then: " + string.Join(", ", extra), 12, brush: "TextDim");
                e.Margin = new Thickness(0, 8, 0, 0);
                wrapper.Children.Add(e);
            }
            var panel = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(0, 14, 0, 0), Child = wrapper };
            g.Margin = new Thickness(0);
            panel.SetResourceReference(Border.BackgroundProperty, "SurfaceAlt");
            s.Children.Add(panel);
        }

        if (t.IsForm)
        {
            var boxes = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
            foreach (var b in t.Boxes)
            {
                var row = new DockPanel { Margin = new Thickness(0, 2, 0, 2) };
                var n = Ui.Text(b.Name, 12.5, FontWeights.SemiBold, wrap: false);
                n.Width = 150;
                DockPanel.SetDock(n, Dock.Left);
                row.Children.Add(n);
                var parts = new List<string>();
                var choices = b.Choices;
                if (choices.Count > 0)
                    parts.Add(string.Join(", ", choices.Take(8)) + (choices.Count > 8 ? $" and {choices.Count - 8} more" : ""));
                if (b.Settings.Count > 0)
                    parts.Add("(" + string.Join(", ", b.Settings) + ")");
                row.Children.Add(Ui.Text(parts.Count == 0 ? "typed in" : string.Join("  ", parts), 12.5, brush: "TextDim"));
                boxes.Children.Add(row);
            }
            s.Children.Add(boxes);
        }
        return Ui.Card(s, 18, 12);
    }

    private Border FullLogCard(FullLog f)
    {
        var s = new StackPanel();
        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        var right = new StackPanel { Orientation = Orientation.Horizontal };
        if (f.ClickEnd)
            right.Children.Add(Chip("clicks End Time Now", "SurfaceAlt", "TextDim", size: 11.5));
        right.Children.Add(EditButton(() => Open(e => e.FullLog(f.Name), FileFor(f.Source))));
        DockPanel.SetDock(right, Dock.Right);
        top.Children.Add(right);
        top.Children.Add(Ui.Text(f.Name, 15.5, FontWeights.SemiBold, wrap: false));
        s.Children.Add(top);
        s.Children.Add(WordingView(f.Synopsis));
        var meta = Ui.Text($"{f.Location}  ·  {f.Topic}  ·  {f.Reference}", 12.5, brush: "TextDim");
        meta.Margin = new Thickness(0, 6, 0, 0);
        s.Children.Add(meta);
        return Ui.Card(s, 18, 12);
    }

    private Border ListCard(TemplateList l)
    {
        var s = new StackPanel();
        var top = new DockPanel();
        var edit = EditButton(() => Open(e => e.List(l.Name), FileFor(l.Source)));
        DockPanel.SetDock(edit, Dock.Right);
        top.Children.Add(edit);
        top.Children.Add(Ui.Text("@" + l.Name, 15, FontWeights.SemiBold, wrap: false));
        s.Children.Add(top);
        var wrap = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        foreach (var item in l.Items)
        {
            var c = Chip(item, "SurfaceAlt", "Text", size: 12.5);
            c.Margin = new Thickness(0, 0, 6, 6);
            wrap.Children.Add(c);
        }
        s.Children.Add(wrap);
        return Ui.Card(s, 18, 12);
    }
}
