using System.IO;
using System.Windows;
using System.Windows.Controls;
using Watchlog.Core;

namespace Watchlog.App.Pages;

/// <summary>
/// The editing screens for the Templates page: a code word, a full daily log
/// or a shared list. Works on a <see cref="TemplateDocument"/>, so only the
/// edited line changes, a backup is made first, and Watchlog picks the new
/// wording up by itself (it watches templates.txt).
/// </summary>
public sealed class TemplateEditor
{
    /// <summary>Which file is being edited: Watchlog's main templates (or the team copy) or my-templates.txt.</summary>
    public required string FilePath { get; init; }
    public required AppData Data { get; init; }
    /// <summary>Called with a message when done (saved, deleted) or null when cancelled.</summary>
    public required Action<string?> Done { get; init; }

    private TemplateDocument _doc = null!;

    private static readonly (string Kind, string Label)[] BoxKinds =
    {
        ("plain", "Text you type"),
        ("list", "A list of choices (pick or type)"),
        ("pick", "A list you must pick from"),
        ("shared", "A shared list (like @tables)"),
        ("next", "Steps: opens on the one after last time"),
        ("now", "The time now (can be changed)"),
        ("time", "A time you type (2130 becomes 21:30)"),
        ("money", "Money (10000 becomes 10,000)"),
        ("percent", "A percentage (67 becomes 67%)"),
        ("clip", "A copied number (copy it first)"),
        ("last", "Remembers what was typed last time"),
        ("alertcopy", "Facial rec alert # (copied in Edge)"),
        ("matchcopy", "Facial rec match % (copied in Edge)"),
    };

    private bool OpenDoc()
    {
        try
        {
            _doc = TemplateDocument.Open(FilePath);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show("Couldn't open " + FilePath + ":\n\n" + e.Message, "Watchlog", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
    }

    private bool IsTeamFile =>
        !string.Equals(Path.GetFullPath(FilePath), Path.GetFullPath(Data.Paths.Templates), StringComparison.OrdinalIgnoreCase)
        && !FilePath.EndsWith("my-templates.txt", StringComparison.OrdinalIgnoreCase);

    private string OtherFile =>
        FilePath.EndsWith("my-templates.txt", StringComparison.OrdinalIgnoreCase)
            ? TemplateParser.Load(Data.Paths, Data.Settings).MainFile
            : Path.Combine(Data.Paths.Home, "my-templates.txt");

    private TemplateDocument? Other()
    {
        try
        {
            return File.Exists(OtherFile) ? TemplateDocument.Open(OtherFile) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private List<string> LoginTriggers() =>
        Enumerable.Range(1, 9).Select(i => Data.Settings.Get("Login" + i, "Trigger", "").Trim()).Where(t => t != "").ToList();

    /// <summary>Writes the document (after checking nobody else changed the file). True when saved.</summary>
    private bool Write(out string backup)
    {
        backup = "";
        if (_doc.ChangedOnDisk())
        {
            MessageBox.Show(Path.GetFileName(FilePath) + " was changed somewhere else after you opened it here (Watchlog's own editor, Notepad or OneDrive).\n\n"
                + "Your change was not saved, so nothing was overwritten. Open it again and make the change once more.",
                "Watchlog", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        try
        {
            backup = _doc.Write(Path.Combine(Data.Paths.Data, "template backups"), DateTime.Now);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show("Couldn't save " + Path.GetFileName(FilePath) + ". Nothing was changed.\n\n" + e.Message
                + "\n\nIf OneDrive isn't running, start it and try again.", "Watchlog", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
    }

    private StackPanel Frame(string title, string subtitle, out StackPanel body)
    {
        var page = new StackPanel();
        var back = new Button { Content = "‹  Back to templates", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 14) };
        back.SetResourceReference(FrameworkElement.StyleProperty, "PlainButton");
        back.Click += (_, _) => Done(null);
        page.Children.Add(back);
        page.Children.Add(Ui.Header(title, subtitle));
        if (IsTeamFile)
            page.Children.Add(Ui.Note("This is the team's shared templates file. A change here reaches every operator's Watchlog.", warn: true));
        body = new StackPanel();
        page.Children.Add(body);
        return page;
    }

    private static StackPanel Buttons(out Button save, out Button cancel, out Button? delete, bool canDelete)
    {
        var row = new DockPanel { Margin = new Thickness(0, 4, 0, 24) };
        delete = null;
        if (canDelete)
        {
            delete = new Button { Content = "Delete" };
            delete.SetResourceReference(FrameworkElement.StyleProperty, "PlainButton");
            DockPanel.SetDock(delete, Dock.Right);
            row.Children.Add(delete);
        }
        var left = new StackPanel { Orientation = Orientation.Horizontal };
        save = new Button { Content = "Save", Margin = new Thickness(0, 0, 8, 0), MinWidth = 90 };
        save.SetResourceReference(FrameworkElement.StyleProperty, "PillOn");
        cancel = new Button { Content = "Cancel", MinWidth = 90 };
        cancel.SetResourceReference(FrameworkElement.StyleProperty, "PlainButton");
        left.Children.Add(save);
        left.Children.Add(cancel);
        row.Children.Add(left);
        var holder = new StackPanel();
        holder.Children.Add(row);
        return holder;
    }

    private static bool Confirm(string text) =>
        MessageBox.Show(text, "Watchlog", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;

    private static Grid TwoColumns(UIElement a, UIElement b, double first = 1, double second = 2)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(first, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(second, GridUnitType.Star) });
        Grid.SetColumn(a, 0);
        Grid.SetColumn(b, 2);
        g.Children.Add(a);
        g.Children.Add(b);
        return g;
    }

    // ---- A code word -------------------------------------------------------

    /// <summary>The editor for a code word. <paramref name="trigger"/> null = a new one.</summary>
    public UIElement? CodeWord(string? trigger)
    {
        if (!OpenDoc())
            return null;
        var original = trigger is null ? null : _doc.Templates.FirstOrDefault(t => t.Trigger == trigger);
        if (trigger is not null && original is null)
        {
            MessageBox.Show(trigger + " isn't in " + Path.GetFileName(FilePath) + " any more.", "Watchlog");
            return null;
        }
        var t = original?.Copy() ?? new EditableTemplate { Line = -1, Section = _doc.Sections.FirstOrDefault().Name ?? "" };
        var other = Other();
        var logins = LoginTriggers();

        var page = Frame(original is null ? "New code word" : "Edit " + original.Trigger,
            "In " + Path.GetFileName(FilePath) + ". Nothing is written until you press Save; a copy of the file is kept first.", out var body);

        // Shortcut, name, section
        var trig = Ui.Input(t.Trigger, mono: true);
        var name = Ui.Input(t.Name);
        var top = TwoColumns(Ui.Field("Shortcut", trig, "Starts with ;  (like ;jack)"), Ui.Field("Name", name, "Shows on the form and in the picker"), 1, 2);
        var topPanel = new StackPanel();
        topPanel.Children.Add(top);
        ComboBox? section = null;
        if (original is null && _doc.Sections.Count > 0)
        {
            section = new ComboBox { FontSize = 14, Padding = new Thickness(8, 6, 8, 6), ItemsSource = _doc.Sections.Select(s => s.Name).Distinct().ToList(), SelectedIndex = 0 };
            topPanel.Children.Add(Ui.Field("Section", section, "Where it goes in the file"));
        }
        body.Children.Add(Ui.Section("Shortcut and name", topPanel));

        // Wording + box helper
        var wording = Ui.Input(t.Wording, multiLine: true);
        wording.MinHeight = 110;
        var repeat = Ui.Check("\"Add another\" button: several in one log, one per line", t.Repeat);
        var wordPanel = new StackPanel();
        wordPanel.Children.Add(Ui.Field("Wording", wording, "Put a box in { } where something gets filled in, or use Insert a box below. Press Enter for a new line."));
        wordPanel.Children.Add(repeat);

        TextBox lastField = wording;
        var boxName = Ui.Input("");
        var kind = new ComboBox { FontSize = 13.5, Padding = new Thickness(8, 6, 8, 6), ItemsSource = BoxKinds.Select(k => k.Label).ToList(), SelectedIndex = 0 };
        var choices = Ui.Input("");
        var allLists = _doc.Lists.Select(l => l.Name).Concat(other?.Lists.Select(l => l.Name) ?? Enumerable.Empty<string>()).Distinct().ToList();
        var shared = new ComboBox { FontSize = 13.5, Padding = new Thickness(8, 6, 8, 6), ItemsSource = allLists.Select(l => "@" + l).ToList(), SelectedIndex = allLists.Count > 0 ? 0 : -1 };
        var choicesField = Ui.Field("Choices", choices, "Separate them with commas or |");
        var sharedField = Ui.Field("Shared list", shared);
        var insert = new Button { Content = "Insert box", VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 14) };
        insert.SetResourceReference(FrameworkElement.StyleProperty, "PlainButton");
        void KindChanged()
        {
            var k = BoxKinds[Math.Max(0, kind.SelectedIndex)].Kind;
            choicesField.Visibility = k is "list" or "pick" or "next" ? Visibility.Visible : Visibility.Collapsed;
            sharedField.Visibility = k == "shared" ? Visibility.Visible : Visibility.Collapsed;
        }
        kind.SelectionChanged += (_, _) => KindChanged();
        KindChanged();
        var helper = new Grid();
        foreach (var w in new[] { 1.0, 1.4, 1.6, 0.0 })
            helper.ColumnDefinitions.Add(new ColumnDefinition { Width = w == 0 ? GridLength.Auto : new GridLength(w, GridUnitType.Star) });
        var c0 = Ui.Field("Box name", boxName);
        c0.Margin = new Thickness(0, 0, 10, 0);
        var c1 = Ui.Field("Kind of box", kind);
        c1.Margin = new Thickness(0, 0, 10, 0);
        var c2 = new Grid { Margin = new Thickness(0, 0, 10, 0) };
        c2.Children.Add(choicesField);
        c2.Children.Add(sharedField);
        Grid.SetColumn(c1, 1);
        Grid.SetColumn(c2, 2);
        Grid.SetColumn(insert, 3);
        helper.Children.Add(c0);
        helper.Children.Add(c1);
        helper.Children.Add(c2);
        helper.Children.Add(insert);
        var helperCard = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 12, 14, 0), Margin = new Thickness(0, 10, 0, 0), Child = helper };
        helperCard.SetResourceReference(Border.BackgroundProperty, "SurfaceAlt");
        var helperTitle = Ui.Text("Insert a box (goes where the cursor was, in the wording or a daily log field)", 12.5, FontWeights.SemiBold, "TextDim");
        helperTitle.Margin = new Thickness(0, 12, 0, 0);
        wordPanel.Children.Add(helperTitle);
        wordPanel.Children.Add(helperCard);
        body.Children.Add(Ui.Section("Wording", wordPanel));

        // Daily log
        var fills = Ui.Check("Also fill the iTrak daily log (Location, Topic, Reference; the wording becomes the Synopsis)", t.FillsDailyLog);
        var loc = Ui.Input(t.Location);
        var topic = Ui.Input(t.Topic);
        var reference = Ui.Input(t.Reference);
        var clickEnd = Ui.Check("Click End Time's Now button when it's filled", t.ClickEnd);
        var alwaysNew = Ui.Check("Always open a new daily log (don't fill the one that's open)", t.AlwaysNew);
        var fieldsGrid = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        for (int i = 0; i < 5; i++)
            fieldsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = i % 2 == 1 ? new GridLength(12) : new GridLength(1, GridUnitType.Star) });
        var f0 = Ui.Field("Location", loc, "%pit% or %slots% = from the list");
        var f1 = Ui.Field("Topic", topic);
        var f2 = Ui.Field("Reference", reference, "Can be empty");
        Grid.SetColumn(f1, 2);
        Grid.SetColumn(f2, 4);
        fieldsGrid.Children.Add(f0);
        fieldsGrid.Children.Add(f1);
        fieldsGrid.Children.Add(f2);
        var dailyFields = new StackPanel();
        dailyFields.Children.Add(fieldsGrid);
        dailyFields.Children.Add(clickEnd);
        dailyFields.Children.Add(alwaysNew);
        var keptAfter = t.After.Where(a => !a.Equals("end", StringComparison.OrdinalIgnoreCase) && !a.Equals("new", StringComparison.OrdinalIgnoreCase)).ToList();
        if (keptAfter.Count > 0)
            dailyFields.Children.Add(Ui.Text("Also kept as they are: " + string.Join(", ", keptAfter), 12, brush: "TextDim"));
        var dailyPanel = new StackPanel();
        dailyPanel.Children.Add(fills);
        dailyPanel.Children.Add(dailyFields);
        body.Children.Add(Ui.Section("Daily log", dailyPanel));

        // Preview + checks
        var preview = new StackPanel();
        var problemsBox = new StackPanel();
        body.Children.Add(Ui.Section("Preview", preview, "boxes show as tags"));
        body.Children.Add(problemsBox);

        var buttons = Buttons(out var save, out var cancel, out var delete, original is not null);
        body.Children.Add(buttons);

        foreach (var box in new[] { wording, loc, topic, reference })
            box.GotKeyboardFocus += (s, _) => lastField = (TextBox)s;

        EditableTemplate Current()
        {
            var c = t.Copy();
            c.Trigger = trig.Text.Trim();
            c.Name = name.Text.Trim();
            c.Wording = wording.Text.Replace("\r\n", "\n");
            c.Repeat = repeat.IsChecked == true;
            c.FillsDailyLog = fills.IsChecked == true;
            c.Location = loc.Text;
            c.Topic = topic.Text;
            c.Reference = reference.Text;
            c.ClickEnd = clickEnd.IsChecked == true;
            c.AlwaysNew = alwaysNew.IsChecked == true;
            if (section?.SelectedItem is string sec)
                c.Section = sec;
            return c;
        }

        void Refresh()
        {
            dailyFields.Visibility = fills.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            var c = Current();
            preview.Children.Clear();
            preview.Children.Add(TemplatesPage.WordingView(c.Wording == "" ? "(no wording yet)" : c.Wording));
            if (c.FillsDailyLog)
            {
                var d = Ui.Text($"Daily log:  {c.Location}  ·  {c.Topic}  ·  {(c.Reference == "" ? "(empty)" : c.Reference)}" + (c.After.Count > 0 ? "  ·  then " + string.Join(", ", c.After) : ""), 12.5, brush: "TextDim");
                d.Margin = new Thickness(0, 10, 0, 0);
                preview.Children.Add(d);
            }
            var line = Ui.Text(c.ToLine(), 12, brush: "TextDim");
            line.FontFamily = new System.Windows.Media.FontFamily("Cascadia Mono, Consolas");
            line.Margin = new Thickness(0, 10, 0, 0);
            line.ToolTip = "The line as it goes in " + Path.GetFileName(FilePath);
            preview.Children.Add(line);

            var problems = _doc.Problems(c, other?.Templates.Select(x => x.Trigger) ?? Enumerable.Empty<string>(), logins,
                other?.Lists.Select(l => l.Name) ?? Enumerable.Empty<string>());
            problemsBox.Children.Clear();
            if (problems.Count > 0)
                problemsBox.Children.Add(Ui.Note(string.Join("\n", problems), warn: true));
            bool changed = original is null || c.ToLine() != original.ToLine();
            save.IsEnabled = problems.Count == 0 && changed;
            save.Opacity = save.IsEnabled ? 1 : 0.5;
        }

        insert.Click += (_, _) =>
        {
            var n = boxName.Text.Trim().Replace("{", "").Replace("}", "").Replace(":", "").Replace("|", "");
            if (n == "")
            {
                boxName.Focus();
                return;
            }
            var k = BoxKinds[Math.Max(0, kind.SelectedIndex)].Kind;
            var items = choices.Text.Split(new[] { ',', '|' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x != "").ToList();
            string code = k switch
            {
                "plain" => "{" + n + "}",
                "list" => items.Count > 0 ? "{" + n + ": " + string.Join(" | ", items) + "}" : "{" + n + "}",
                "pick" => "{" + n + ": pick | " + string.Join(" | ", items) + "}",
                "next" => "{" + n + ": next | " + string.Join(" | ", items) + "}",
                "shared" => shared.SelectedItem is string l ? "{" + n + ": " + l + "}" : "{" + n + "}",
                _ => "{" + n + ": " + k + "}",
            };
            int at = Math.Clamp(lastField.CaretIndex, 0, lastField.Text.Length);
            lastField.Text = lastField.Text.Insert(at, code);
            lastField.CaretIndex = at + code.Length;
            lastField.Focus();
            boxName.Text = "";
            choices.Text = "";
        };

        foreach (var box in new[] { trig, name, wording, loc, topic, reference })
            box.TextChanged += (_, _) => Refresh();
        foreach (var c in new[] { repeat, fills, clickEnd, alwaysNew })
        {
            c.Checked += (_, _) => Refresh();
            c.Unchecked += (_, _) => Refresh();
        }
        if (section is not null)
            section.SelectionChanged += (_, _) => Refresh();

        save.Click += (_, _) =>
        {
            var c = Current();
            _doc.Save(c);
            if (Write(out var backup))
                Done($"Saved {c.Trigger}. Watchlog picks it up by itself in a couple of seconds." + (backup != "" ? " The file as it was is kept in template backups." : ""));
            else
                OpenDoc();
        };
        cancel.Click += (_, _) => Done(null);
        if (delete is not null)
        {
            delete.Click += (_, _) =>
            {
                if (!Confirm($"Delete {original!.Trigger} ({original.Name})?\n\nA copy of the file is kept in template backups first."))
                    return;
                _doc.DeleteLine(original.Line);
                if (Write(out _))
                    Done($"Deleted {original.Trigger}.");
                else
                    OpenDoc();
            };
        }
        Refresh();
        page.Loaded += (_, _) => (original is null ? trig : wording).Focus();
        if (original is null)
            trig.CaretIndex = trig.Text.Length;
        return page;
    }

    // ---- A full daily log --------------------------------------------------

    public UIElement? FullLog(string? name)
    {
        if (!OpenDoc())
            return null;
        var original = name is null ? null : _doc.FullLogs.FirstOrDefault(f => f.Name == name);
        if (name is not null && original is null)
            return null;
        var page = Frame(original is null ? "New full daily log" : "Edit " + original.Name,
            "Ctrl+Alt+F lists these. Watchlog opens a new daily log in iTrak and fills in all four.", out var body);

        var n = Ui.Input(original?.Name ?? "");
        var loc = Ui.Input(original?.Location ?? "");
        var topic = Ui.Input(original?.Topic ?? "");
        var reference = Ui.Input(original?.Reference ?? "");
        var syn = Ui.Input(original?.Synopsis ?? "", multiLine: true);
        var end = Ui.Check("Click End Time's Now button when it's filled", original?.ClickEnd ?? false);
        var panel = new StackPanel();
        panel.Children.Add(Ui.Field("Name", n, "What you pick in the list (Break, Table Drop...)"));
        var g = new Grid();
        for (int i = 0; i < 5; i++)
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = i % 2 == 1 ? new GridLength(12) : new GridLength(1, GridUnitType.Star) });
        var f1 = Ui.Field("Topic", topic);
        var f2 = Ui.Field("Reference", reference);
        Grid.SetColumn(f1, 2);
        Grid.SetColumn(f2, 4);
        g.Children.Add(Ui.Field("Location", loc));
        g.Children.Add(f1);
        g.Children.Add(f2);
        panel.Children.Add(g);
        panel.Children.Add(Ui.Field("Synopsis", syn, "{Bay} = the bay from the start of shift; {Bay?} asks which bay. One line."));
        panel.Children.Add(end);
        body.Children.Add(Ui.Section("The log", panel));
        var problemsBox = new StackPanel();
        body.Children.Add(problemsBox);
        body.Children.Add(Buttons(out var save, out var cancel, out var delete, original is not null));

        EditableFullLog Current() => new()
        {
            Line = original?.Line ?? -1,
            Name = n.Text.Trim(),
            Location = loc.Text.Trim(),
            Topic = topic.Text.Trim(),
            Reference = reference.Text.Trim(),
            Synopsis = syn.Text.Trim().Replace("\r\n", " ").Replace("\n", " "),
            ClickEnd = end.IsChecked == true,
        };

        void Refresh()
        {
            var c = Current();
            var p = new List<string>();
            if (c.Name == "")
                p.Add("Type a name.");
            if (c.Name.Contains('=') || c.Name.Contains('|'))
                p.Add("The name can't have = or | in it.");
            if (_doc.FullLogs.Any(f => f.Line != c.Line && string.Equals(f.Name, c.Name, StringComparison.OrdinalIgnoreCase)))
                p.Add(c.Name + " is already a full daily log.");
            if (new[] { c.Location, c.Topic, c.Reference }.Any(x => TemplateParser.SplitTop(x).Count > 1))
                p.Add("Location, Topic and Reference can't have | in them.");
            if (c.Synopsis == "")
                p.Add("Type the synopsis.");
            problemsBox.Children.Clear();
            if (p.Count > 0)
                problemsBox.Children.Add(Ui.Note(string.Join("\n", p), warn: true));
            save.IsEnabled = p.Count == 0 && (original is null || c.ToLine() != original.ToLine());
            save.Opacity = save.IsEnabled ? 1 : 0.5;
        }

        foreach (var b in new[] { n, loc, topic, reference, syn })
            b.TextChanged += (_, _) => Refresh();
        end.Checked += (_, _) => Refresh();
        end.Unchecked += (_, _) => Refresh();
        save.Click += (_, _) =>
        {
            var c = Current();
            _doc.Save(c);
            if (Write(out _))
                Done($"Saved the full daily log {c.Name}.");
            else
                OpenDoc();
        };
        cancel.Click += (_, _) => Done(null);
        if (delete is not null)
        {
            delete.Click += (_, _) =>
            {
                if (!Confirm($"Delete the full daily log {original!.Name}?\n\nA copy of the file is kept in template backups first."))
                    return;
                _doc.DeleteLine(original.Line);
                if (Write(out _))
                    Done($"Deleted {original.Name}.");
                else
                    OpenDoc();
            };
        }
        Refresh();
        page.Loaded += (_, _) => n.Focus();
        return page;
    }

    // ---- A shared list -----------------------------------------------------

    public UIElement? List(string? name)
    {
        if (!OpenDoc())
            return null;
        var original = name is null ? null : _doc.Lists.FirstOrDefault(l => l.Name == name);
        if (name is not null && original is null)
            return null;
        var users = _doc.Templates.Where(t => name is not null && (t.Wording + t.Location + t.Topic + t.Reference).Contains("@" + name, StringComparison.OrdinalIgnoreCase)
            || name is not null && (t.Location + t.Topic + t.Reference).Contains("%" + name + "%", StringComparison.OrdinalIgnoreCase)).Select(t => t.Trigger).ToList();
        var page = Frame(original is null ? "New shared list" : "Edit @" + original.Name,
            users.Count > 0 ? "Used by " + string.Join(", ", users) : "Any box can use it with @name, like {Table: @tables}", out var body);

        var n = Ui.Input(original?.Name ?? "", mono: true);
        n.IsReadOnly = original is not null && users.Count > 0;
        var items = Ui.Input(string.Join("\n", original?.Items ?? new List<string>()), multiLine: true);
        items.MinHeight = 180;
        var panel = new StackPanel();
        panel.Children.Add(Ui.Field("List name", n, n.IsReadOnly ? "Can't be renamed while code words use it." : "No spaces, like tables"));
        panel.Children.Add(Ui.Field("Items, one per line", items, "short=Long works too: 2=Pit 2 means typing 2 gives Pit 2"));
        body.Children.Add(Ui.Section("The list", panel));
        var problemsBox = new StackPanel();
        body.Children.Add(problemsBox);
        body.Children.Add(Buttons(out var save, out var cancel, out var delete, original is not null && users.Count == 0));

        EditableList Current() => new()
        {
            Line = original?.Line ?? -1,
            Name = n.Text.Trim().TrimStart('@'),
            Items = items.Text.Replace("\r\n", "\n").Split('\n').Select(x => x.Trim()).Where(x => x != "").ToList(),
        };

        void Refresh()
        {
            var c = Current();
            var p = new List<string>();
            if (c.Name == "" || c.Name.Any(ch => !(char.IsLetterOrDigit(ch) || ch is '_' or '-')))
                p.Add("The name can only have letters, numbers, - and _.");
            if (_doc.Lists.Any(l => l.Line != c.Line && string.Equals(l.Name, c.Name, StringComparison.OrdinalIgnoreCase)))
                p.Add("@" + c.Name + " already exists.");
            if (c.Items.Count == 0)
                p.Add("Add at least one item.");
            if (c.Items.Any(i => i.Contains('|') || i.Contains('{') || i.Contains('}')))
                p.Add("Items can't have | { or } in them.");
            problemsBox.Children.Clear();
            if (p.Count > 0)
                problemsBox.Children.Add(Ui.Note(string.Join("\n", p), warn: true));
            save.IsEnabled = p.Count == 0 && (original is null || c.ToLine() != original.ToLine());
            save.Opacity = save.IsEnabled ? 1 : 0.5;
        }

        n.TextChanged += (_, _) => Refresh();
        items.TextChanged += (_, _) => Refresh();
        save.Click += (_, _) =>
        {
            var c = Current();
            _doc.Save(c);
            if (Write(out _))
                Done($"Saved @{c.Name}.");
            else
                OpenDoc();
        };
        cancel.Click += (_, _) => Done(null);
        if (delete is not null)
        {
            delete.Click += (_, _) =>
            {
                if (!Confirm($"Delete the list @{original!.Name}?\n\nA copy of the file is kept in template backups first."))
                    return;
                _doc.DeleteLine(original.Line);
                if (Write(out _))
                    Done($"Deleted @{original.Name}.");
                else
                    OpenDoc();
            };
        }
        Refresh();
        page.Loaded += (_, _) => (original is null ? n : items).Focus();
        return page;
    }
}
