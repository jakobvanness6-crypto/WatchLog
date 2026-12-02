using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Watchlog.App;

/// <summary>
/// Small building blocks so every page looks the same: cards, number
/// tiles, headings and bars. Colours come from App.xaml (light / dark).
/// </summary>
public static class Ui
{
    public static TextBlock Text(string text, double size = 14, FontWeight? weight = null, string brush = "Text", bool wrap = true)
    {
        var t = new TextBlock { Text = text, FontSize = size, TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap };
        if (!wrap)
            t.TextTrimming = TextTrimming.CharacterEllipsis;
        if (weight is { } w)
            t.FontWeight = w;
        t.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return t;
    }

    public static TextBlock Icon(string glyph, double size = 16, string brush = "Accent")
    {
        var t = new TextBlock { Text = glyph, FontSize = size, VerticalAlignment = VerticalAlignment.Center };
        t.SetResourceReference(TextBlock.FontFamilyProperty, "IconFont");
        t.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return t;
    }

    public static Border Card(UIElement child, double padding = 20, double bottom = 16)
    {
        var b = new Border
        {
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(padding),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 0, bottom),
            Child = child,
        };
        b.SetResourceReference(Border.BackgroundProperty, "Surface");
        b.SetResourceReference(Border.BorderBrushProperty, "Border");
        return b;
    }

    /// <summary>Card with a small heading line.</summary>
    public static Border Section(string title, UIElement body, string? note = null)
    {
        var s = new StackPanel();
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
        if (note is not null)
        {
            var n = Text(note, 12, brush: "TextDim", wrap: false);
            n.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(n, Dock.Right);
            head.Children.Add(n);
        }
        head.Children.Add(Text(title, 15, FontWeights.SemiBold));
        s.Children.Add(head);
        s.Children.Add(body);
        return Card(s);
    }

    /// <summary>A number tile: small label, big number, small line under it.</summary>
    public static Border Tile(string glyph, string label, string value, string? sub = null, string accent = "Accent")
    {
        var s = new StackPanel();
        var top = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        var badge = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(8), Child = Icon(glyph, 15, accent) };
        ((TextBlock)badge.Child).HorizontalAlignment = HorizontalAlignment.Center;
        badge.SetResourceReference(Border.BackgroundProperty, "AccentSoft");
        top.Children.Add(badge);
        var l = Text(label, 13, brush: "TextDim", wrap: false);
        l.Margin = new Thickness(10, 0, 0, 0);
        l.VerticalAlignment = VerticalAlignment.Center;
        top.Children.Add(l);
        s.Children.Add(top);
        s.Children.Add(Text(value, 28, FontWeights.SemiBold, wrap: false));
        if (sub is not null)
        {
            var u = Text(sub, 12, brush: "TextDim");
            u.Margin = new Thickness(0, 4, 0, 0);
            s.Children.Add(u);
        }
        var card = Card(s, 18, 0);
        card.Margin = new Thickness(0, 0, 14, 14);
        return card;
    }

    /// <summary>Tiles side by side, same width each.</summary>
    public static UniformGrid Row(params UIElement[] items)
    {
        var g = new UniformGrid { Rows = 1, Columns = items.Length, Margin = new Thickness(0, 0, -14, 2) };
        foreach (var i in items)
            g.Children.Add(i);
        return g;
    }

    public static StackPanel Header(string title, string subtitle)
    {
        var s = new StackPanel { Margin = new Thickness(0, 0, 0, 22) };
        s.Children.Add(Text(title, 26, FontWeights.SemiBold));
        var sub = Text(subtitle, 14, brush: "TextDim");
        sub.Margin = new Thickness(0, 4, 0, 0);
        s.Children.Add(sub);
        return s;
    }

    /// <summary>A rounded bar filled to <paramref name="fraction"/> (0 to 1).</summary>
    public static Grid Bar(double fraction, double height = 8, string brush = "Accent")
    {
        fraction = double.IsFinite(fraction) ? Math.Clamp(fraction, 0, 1) : 0;
        var g = new Grid { Height = height, VerticalAlignment = VerticalAlignment.Center };
        var track = new Border { CornerRadius = new CornerRadius(height / 2) };
        track.SetResourceReference(Border.BackgroundProperty, "SurfaceAlt");
        g.Children.Add(track);
        var inner = new Grid();
        inner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(fraction, GridUnitType.Star) });
        inner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - fraction, GridUnitType.Star) });
        if (fraction > 0)
        {
            var fill = new Border { CornerRadius = new CornerRadius(height / 2) };
            fill.SetResourceReference(Border.BackgroundProperty, brush);
            inner.Children.Add(fill);
        }
        g.Children.Add(inner);
        return g;
    }

    /// <summary>A thin line between rows.</summary>
    public static Border Divider()
    {
        var b = new Border { Height = 1, Margin = new Thickness(0, 10, 0, 10) };
        b.SetResourceReference(Border.BackgroundProperty, "Border");
        return b;
    }

    public static TextBlock Empty(string text)
    {
        var t = Text(text, 13, brush: "TextDim");
        t.Margin = new Thickness(0, 4, 0, 4);
        return t;
    }

    public static Button MakeButton(string text, RoutedEventHandler click, bool on = false)
    {
        var b = new Button { Content = text, Margin = new Thickness(0, 0, 8, 0) };
        b.SetResourceReference(FrameworkElement.StyleProperty, on ? "PillOn" : "PlainButton");
        b.Click += click;
        return b;
    }

    /// <summary>A text box in the app's look. Multi-line ones wrap and take Enter.</summary>
    public static TextBox Input(string text = "", bool multiLine = false, bool mono = false, double size = 14)
    {
        var t = new TextBox
        {
            Text = text,
            FontSize = size,
            Padding = new Thickness(9, 7, 9, 7),
            BorderThickness = new Thickness(1),
        };
        if (multiLine)
        {
            t.AcceptsReturn = true;
            t.TextWrapping = TextWrapping.Wrap;
            t.MinHeight = 96;
            t.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        }
        if (mono)
            t.FontFamily = new FontFamily("Cascadia Mono, Consolas");
        t.SetResourceReference(Control.BackgroundProperty, "Surface");
        t.SetResourceReference(Control.ForegroundProperty, "Text");
        t.SetResourceReference(Control.BorderBrushProperty, "Border");
        t.SetResourceReference(TextBoxBase.CaretBrushProperty, "Text");
        return t;
    }

    /// <summary>A small label above a field, with the field under it.</summary>
    public static StackPanel Field(string label, UIElement field, string? help = null)
    {
        var s = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
        var l = Text(label, 12.5, FontWeights.SemiBold, "TextDim");
        l.Margin = new Thickness(0, 0, 0, 5);
        s.Children.Add(l);
        s.Children.Add(field);
        if (help is not null)
        {
            var h = Text(help, 12, brush: "TextDim");
            h.Margin = new Thickness(0, 4, 0, 0);
            s.Children.Add(h);
        }
        return s;
    }

    public static CheckBox Check(string text, bool on)
    {
        var c = new CheckBox { Content = text, IsChecked = on, FontSize = 13.5, Margin = new Thickness(0, 4, 0, 4), VerticalContentAlignment = VerticalAlignment.Center };
        c.SetResourceReference(Control.ForegroundProperty, "Text");
        return c;
    }

    /// <summary>A coloured note: "good" (accent) or "warn" (amber).</summary>
    public static Border Note(string text, bool warn = false)
    {
        var t = Text(text, 13.5);
        var b = new Border
        {
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14, 10, 14, 10),
            Margin = new Thickness(0, 0, 0, 14),
            BorderThickness = new Thickness(3, 0, 0, 0),
            Child = t,
        };
        b.SetResourceReference(Border.BackgroundProperty, warn ? "SurfaceAlt" : "AccentSoft");
        b.SetResourceReference(Border.BorderBrushProperty, warn ? "Amber" : "Accent");
        return b;
    }

    public static string GoodPart(DateTime now) =>
        now.Hour < 5 ? "Good evening" : now.Hour < 12 ? "Good morning" : now.Hour < 18 ? "Good afternoon" : "Good evening";

    public static SolidColorBrush Brush(string key) => (SolidColorBrush)Application.Current.Resources[key];
}
