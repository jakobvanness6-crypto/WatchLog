using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Watchlog.App.Pages;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// The quick picker (Watchlog's Ctrl+Alt+Space finder) in the new look.
/// Picking a code word types it into the window you were in, so your
/// Watchlog opens its form exactly as when you type it yourself. Picking a
/// full daily log opens Watchlog's Ctrl+Alt+F list and runs it there.
/// </summary>
public sealed class PickerWindow : Window
{
    private readonly AppData _data;
    private readonly IntPtr _target;
    private readonly List<PickItem> _all;
    private readonly List<string> _pins;
    private readonly List<string> _recent;
    private readonly Dictionary<string, int> _uses;
    private readonly string _prefix;
    private readonly string _pinsFile;
    private readonly TextBox _search;
    private readonly ListBox _list;
    private readonly ContentControl _preview;
    private readonly Border _previewPane;
    private readonly ColumnDefinition _previewCol;
    private readonly TextBlock _status;
    private List<PickItem> _rows = new();
    private bool _running;

    private static bool _compact;

    public PickerWindow(AppData data, IntPtr target)
    {
        _data = data;
        _target = target;
        var set = TemplateParser.Load(data.Paths, data.Settings);
        _all = Picker.AllItems(set);
        _pinsFile = Path.Combine(Path.GetDirectoryName(set.MainFile) is { Length: > 0 } dir && set.MainFile == data.Paths.Templates ? dir : data.Paths.Home, "picker pins.txt");
        _pins = Picker.ReadPins(_pinsFile);
        var pickerIni = IniFile.Load(Path.Combine(data.Paths.Data, "picker.ini"));
        _recent = Picker.ReadRecent(pickerIni);
        _uses = Picker.ReadUses(pickerIni);
        _prefix = data.Cfg("Triggers", "Prefix", ";").Trim();

        Title = "Watchlog quick picker";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        Topmost = true;
        ShowInTaskbar = false;
        Width = 820;
        Height = 500;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");

        var card = new Border { CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(1), Margin = new Thickness(18), Padding = new Thickness(16) };
        card.SetResourceReference(Border.BackgroundProperty, "Surface");
        card.SetResourceReference(Border.BorderBrushProperty, "Border");
        card.Effect = new DropShadowEffect { BlurRadius = 24, ShadowDepth = 4, Opacity = 0.28, Color = Colors.Black };
        Content = card;

        var root = new DockPanel();
        card.Child = root;

        // Search line
        var top = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        _search = Ui.Input("", size: 16);
        _search.Padding = new Thickness(40, 10, 12, 10);
        var icon = Ui.Icon("", 16, "Accent");
        icon.Margin = new Thickness(14, 0, 0, 0);
        icon.IsHitTestVisible = false;
        var hint = Ui.Text("Find a code word or full daily log: name, shortcut, first letters, or any word", 15, brush: "TextDim", wrap: false);
        hint.Margin = new Thickness(42, 0, 0, 0);
        hint.VerticalAlignment = VerticalAlignment.Center;
        hint.IsHitTestVisible = false;
        top.Children.Add(_search);
        top.Children.Add(icon);
        top.Children.Add(hint);
        DockPanel.SetDock(top, Dock.Top);
        root.Children.Add(top);

        // Footer
        var foot = new DockPanel { Margin = new Thickness(2, 10, 0, 0) };
        var compact = Ui.Check("Compact", _compact);
        compact.FontSize = 12.5;
        DockPanel.SetDock(compact, Dock.Right);
        foot.Children.Add(compact);
        _status = Ui.Text("Enter runs it   ·   Numpad 1-9 runs that row   ·   Ctrl+P pins   ·   Esc closes", 12, brush: "TextDim", wrap: false);
        _status.VerticalAlignment = VerticalAlignment.Center;
        foot.Children.Add(_status);
        DockPanel.SetDock(foot, Dock.Bottom);
        root.Children.Add(foot);

        // List + preview
        var body = new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) });
        _previewCol = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
        body.ColumnDefinitions.Add(_previewCol);
        _list = new ListBox { BorderThickness = new Thickness(0), Background = Brushes.Transparent, Focusable = false };
        _list.SetResourceReference(ItemsControl.ItemContainerStyleProperty, "PickRow");
        ScrollViewer.SetHorizontalScrollBarVisibility(_list, ScrollBarVisibility.Disabled);
        body.Children.Add(_list);
        _preview = new ContentControl();
        var previewScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _preview, Focusable = false };
        _previewPane = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(12, 0, 0, 0), Child = previewScroll };
        _previewPane.SetResourceReference(Border.BackgroundProperty, "SurfaceAlt");
        Grid.SetColumn(_previewPane, 1);
        body.Children.Add(_previewPane);
        root.Children.Add(body);

        void ApplyCompact()
        {
            _previewPane.Visibility = _compact ? Visibility.Collapsed : Visibility.Visible;
            _previewCol.Width = _compact ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            Width = _compact ? 520 : 820;
        }
        compact.Checked += (_, _) => { _compact = true; ApplyCompact(); };
        compact.Unchecked += (_, _) => { _compact = false; ApplyCompact(); };
        ApplyCompact();

        _search.TextChanged += (_, _) =>
        {
            hint.Visibility = _search.Text == "" ? Visibility.Visible : Visibility.Collapsed;
            Fill();
        };
        _list.SelectionChanged += (_, _) => ShowPreview();
        _list.MouseDoubleClick += (_, _) => RunSelected();
        PreviewKeyDown += OnKey;
        Deactivated += (_, _) =>
        {
            if (!_running)
                Close();
        };
        Loaded += (_, _) =>
        {
            Activate();
            _search.Focus();
            Keyboard.Focus(_search);
        };
        Fill();
    }

    private void Fill()
    {
        _rows = Picker.Find(_search.Text, _all, _pins, _recent, _uses);
        _list.Items.Clear();
        for (int i = 0; i < _rows.Count; i++)
            _list.Items.Add(new ListBoxItem { Content = Row(_rows[i], i), Tag = _rows[i] });
        if (_list.Items.Count > 0)
        {
            _list.SelectedIndex = 0;
            _list.ScrollIntoView(_list.Items[0]);
        }
        else
        {
            _preview.Content = Ui.Empty("Nothing matches. Esc closes.");
        }
    }

    private UIElement Row(PickItem it, int index)
    {
        var g = new DockPanel();
        var num = Ui.Text(index < 9 ? (index + 1).ToString() : "", 12, FontWeights.SemiBold, "TextDim", wrap: false);
        num.Width = 20;
        num.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(num, Dock.Left);
        g.Children.Add(num);
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (it.Pinned)
            right.Children.Add(Ui.Icon("", 12, "Amber"));
        else if (it.Tag == "recent")
            right.Children.Add(Ui.Icon("", 12, "TextDim"));
        var kind = Ui.Text(it.Kind == 'e' ? "full log" : it.Trigger, 12.5, brush: it.Kind == 'e' ? "TextDim" : "Accent", wrap: false);
        kind.Margin = new Thickness(8, 0, 0, 0);
        if (it.Kind == 't')
            kind.FontFamily = new FontFamily("Cascadia Mono, Consolas");
        right.Children.Add(kind);
        DockPanel.SetDock(right, Dock.Right);
        g.Children.Add(right);
        var title = Ui.Text(it.Title, 14.5, it.Tag == "pin" ? FontWeights.SemiBold : FontWeights.Normal, wrap: false);
        title.VerticalAlignment = VerticalAlignment.Center;
        g.Children.Add(title);
        return g;
    }

    private PickItem? Selected => (_list.SelectedItem as ListBoxItem)?.Tag as PickItem;

    private void ShowPreview()
    {
        var it = Selected;
        if (it is null)
            return;
        var s = new StackPanel();
        s.Children.Add(Ui.Text(it.Title, 16, FontWeights.SemiBold));
        var sub = Ui.Text(it.Kind == 'e' ? "Full daily log: opens a new daily log in iTrak and fills it in" : it.Trigger + (it.Template!.IsForm ? "  ·  opens the form" : "  ·  no boxes"), 12.5, brush: "TextDim");
        sub.Margin = new Thickness(0, 2, 0, 12);
        s.Children.Add(sub);
        if (it.Kind == 'e')
        {
            var e = it.FullLog!;
            s.Children.Add(TemplatesPage.WordingView(e.Synopsis, 13.5));
            var m = Ui.Text($"{e.Location}  ·  {e.Topic}  ·  {e.Reference}" + (e.ClickEnd ? "  ·  End Time Now" : ""), 12.5, brush: "TextDim");
            m.Margin = new Thickness(0, 10, 0, 0);
            s.Children.Add(m);
        }
        else
        {
            var t = it.Template!;
            s.Children.Add(TemplatesPage.WordingView(t.Wording, 13.5));
            if (t.FillsDailyLog)
            {
                var m = Ui.Text("Daily log:  " + string.Join("  ·  ", t.DailyLog.Take(3).Select(x => x == "" ? "(empty)" : x)), 12.5, brush: "TextDim");
                m.Margin = new Thickness(0, 10, 0, 0);
                s.Children.Add(m);
            }
        }
        _preview.Content = s;
    }

    private void Move(int by)
    {
        if (_list.Items.Count == 0)
            return;
        var i = Math.Clamp(_list.SelectedIndex + by, 0, _list.Items.Count - 1);
        _list.SelectedIndex = i;
        _list.ScrollIntoView(_list.Items[i]);
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        var ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        switch (e.Key)
        {
            case Key.Down: Move(1); e.Handled = true; break;
            case Key.Up: Move(-1); e.Handled = true; break;
            case Key.PageDown: Move(8); e.Handled = true; break;
            case Key.PageUp: Move(-8); e.Handled = true; break;
            case Key.Enter: RunSelected(); e.Handled = true; break;
            case Key.Escape: Close(); e.Handled = true; break;
            case Key.P when ctrl: TogglePin(); e.Handled = true; break;
            case >= Key.NumPad1 and <= Key.NumPad9:
                int n = e.Key - Key.NumPad1;
                if (n < _list.Items.Count)
                {
                    _list.SelectedIndex = n;
                    RunSelected();
                }
                e.Handled = true;
                break;
        }
    }

    private void TogglePin()
    {
        var it = Selected;
        if (it is null)
            return;
        if (_pins.Contains(it.Key))
            _pins.Remove(it.Key);
        else
            _pins.Add(it.Key);
        if (!Picker.SavePins(_pinsFile, _pins))
            _status.Text = "Couldn't save the pins (picker pins.txt beside templates.txt).";
        else
            _status.Text = _pins.Contains(it.Key) ? $"Pinned {it.Title}. Pins show first when the box is empty." : $"Unpinned {it.Title}.";
        var keep = _list.SelectedIndex;
        Fill();
        if (keep < _list.Items.Count)
            _list.SelectedIndex = keep;
    }

    private async void RunSelected()
    {
        var it = Selected;
        if (it is null || _running)
            return;
        _running = true;
        Hide();
        var target = _target;
        string? problem = null;
        await Task.Run(() =>
        {
            if (target != IntPtr.Zero && Native.IsWindow(target))
                Native.SetForegroundWindow(target);
            Thread.Sleep(160);
            Native.WaitForModifiersUp();
            if (it.Kind == 't')
            {
                Native.TypeText(Picker.Typed(it.Trigger, _prefix));
                return;
            }
            // A full daily log: Watchlog's own Ctrl+Alt+F list runs it
            var keyText = _data.Settings.Get("Hotkeys", "entrypick", "").Trim();
            var key = Hotkey.Parse(keyText == "" ? "^!f" : keyText) ?? Hotkey.Parse("^!f")!.Value;
            Native.PressChord(key);
            IntPtr list = IntPtr.Zero;
            for (int i = 0; i < 60 && list == IntPtr.Zero; i++)
            {
                Thread.Sleep(50);
                list = Native.FindWindow(null, "Full-entry daily log");
            }
            if (list == IntPtr.Zero)
            {
                problem = $"Watchlog's full daily log list ({key.Text}) didn't open. Is Watchlog running?";
                return;
            }
            Native.SetForegroundWindow(list);
            Thread.Sleep(120);
            Native.TypeText(it.Title);
            Thread.Sleep(120);
            Native.PressKey(Native.VK_RETURN);
        });
        Close();
        if (problem is not null)
            MessageBox.Show(problem, "Watchlog", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
