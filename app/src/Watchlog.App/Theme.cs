using System.Windows;
using System.Windows.Media;

namespace Watchlog.App;

/// <summary>Light look (default) and dark look, following Watchlog's own [Look] Dark= setting.</summary>
public static class Theme
{
    private static readonly Dictionary<string, string> Dark = new()
    {
        ["Bg"] = "#121817",
        ["Surface"] = "#1B2322",
        ["SurfaceAlt"] = "#222C2B",
        ["Border"] = "#2E3A39",
        ["Text"] = "#E6EEED",
        ["TextDim"] = "#98A9A7",
        ["Accent"] = "#2AB3A5",
        ["AccentText"] = "#06201D",
        ["AccentSoft"] = "#163633",
        ["Amber"] = "#F0AC3C",
        ["Sidebar"] = "#0B1A19",
        ["SidebarText"] = "#E6F4F2",
        ["SidebarDim"] = "#7FAFA9",
        ["SidebarHover"] = "#132927",
        ["SidebarSelected"] = "#183A37",
    };

    public static bool IsDark { get; private set; }

    public static void Apply(bool dark)
    {
        if (!dark || IsDark)
            return;
        IsDark = true;
        var res = Application.Current.Resources;
        foreach (var (key, hex) in Dark)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            res[key] = brush;
        }
    }
}
