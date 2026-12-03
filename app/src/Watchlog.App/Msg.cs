using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Watchlog.App;

/// <summary>
/// A message box in Watchlog's own look (follows the dark look, same fonts and buttons as the rest),
/// with the same Show(...) calls as Windows' MessageBox so it can stand in for it. Safe from any thread.
/// </summary>
internal static class Msg
{
    public static MessageBoxResult Show(string text) => Show(text, "Watchlog");

    public static MessageBoxResult Show(string text, string caption, MessageBoxButton buttons = MessageBoxButton.OK,
        MessageBoxImage icon = MessageBoxImage.None, MessageBoxResult defaultResult = MessageBoxResult.None)
    {
        var app = Application.Current;
        if (app is null)
            return MessageBoxResult.None;
        if (!app.Dispatcher.CheckAccess())
            return app.Dispatcher.Invoke(() => Show(text, caption, buttons, icon, defaultResult));
        return Build(text, caption, buttons, icon, defaultResult);
    }

    /// <summary>The same, with an owner window (the count sheet asks over itself).</summary>
    public static MessageBoxResult Show(Window owner, string text, string caption, MessageBoxButton buttons = MessageBoxButton.OK,
        MessageBoxImage icon = MessageBoxImage.None, MessageBoxResult defaultResult = MessageBoxResult.None)
        => Show(text, caption, buttons, icon, defaultResult);

    private static MessageBoxResult Build(string text, string caption, MessageBoxButton buttons, MessageBoxImage icon, MessageBoxResult def)
    {
        var result = MessageBoxResult.None;
        var win = new Window
        {
            Title = caption.StartsWith("Watchlog", StringComparison.Ordinal) ? caption : "Watchlog - " + caption,
            SizeToContent = SizeToContent.WidthAndHeight, MaxWidth = 600, MinWidth = 380, MaxHeight = 700,
            ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Topmost = true, ShowInTaskbar = true,
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI"),
        };
        win.SetResourceReference(Window.BackgroundProperty, "Surface");
        var root = new DockPanel { Margin = new Thickness(22, 20, 22, 18) };

        var bar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        DockPanel.SetDock(bar, Dock.Bottom);
        root.Children.Add(bar);

        void Done(MessageBoxResult r)
        {
            result = r;
            win.Close();
        }

        var labels = buttons switch
        {
            MessageBoxButton.OKCancel => new[] { ("OK", MessageBoxResult.OK), ("Cancel", MessageBoxResult.Cancel) },
            MessageBoxButton.YesNo => new[] { ("Yes", MessageBoxResult.Yes), ("No", MessageBoxResult.No) },
            MessageBoxButton.YesNoCancel => new[] { ("Yes", MessageBoxResult.Yes), ("No", MessageBoxResult.No), ("Cancel", MessageBoxResult.Cancel) },
            _ => new[] { ("OK", MessageBoxResult.OK) },
        };
        if (def == MessageBoxResult.None)
            def = labels[0].Item2;
        // what Esc and the window's own close button mean
        var escape = buttons switch
        {
            MessageBoxButton.YesNo => MessageBoxResult.No,
            MessageBoxButton.OK => MessageBoxResult.OK,
            _ => MessageBoxResult.Cancel,
        };
        Button? focus = null;
        foreach (var (label, r) in labels)
        {
            var b = Ui.MakeButton(label, (_, _) => Done(r), on: r == def);
            b.MinWidth = 84;
            b.Margin = new Thickness(8, 0, 0, 0);
            bar.Children.Add(b);
            if (r == def)
                focus = b;
        }

        var head = new DockPanel();
        var (glyph, brush) = icon switch
        {
            MessageBoxImage.Warning => ("", "Amber"),
            MessageBoxImage.Error => ("", "Amber"),
            MessageBoxImage.Question => ("", "Accent"),
            MessageBoxImage.Information => ("", "Accent"),
            _ => ("", "Accent"),
        };
        if (glyph != "")
        {
            var g = Ui.Icon(glyph, 26, brush);
            g.Margin = new Thickness(0, 2, 16, 0);
            g.VerticalAlignment = VerticalAlignment.Top;
            DockPanel.SetDock(g, Dock.Left);
            head.Children.Add(g);
        }
        var body = Ui.Text(text, 14);
        body.MaxWidth = 480;
        head.Children.Add(new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 520, Focusable = false });
        root.Children.Add(head);
        win.Content = root;

        win.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Done(escape);
            }
        };
        win.Closed += (_, _) => { };
        win.Loaded += (_, _) =>
        {
            win.Activate();
            focus?.Focus();
        };
        win.ShowDialog();
        return result == MessageBoxResult.None ? escape : result;
    }
}
