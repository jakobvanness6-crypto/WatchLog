using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace Watchlog.App.Pages;

/// <summary>About: what this preview is, what it reads, version and licence.</summary>
public sealed class AboutPage : IPage
{
    public event EventHandler? Changed { add { } remove { } }

    public UIElement Build(AppData d, MainWindow window)
    {
        var version = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "4.0 preview";
        var plus = version.IndexOf('+');
        if (plus > 0)
            version = version[..plus];

        var page = new StackPanel();
        page.Children.Add(Ui.Header("About Watchlog", "Watchlog " + version));

        var what = new StackPanel();
        foreach (var line in new[]
        {
            "Watchlog types your standard surveillance log entries for you. Type a short code word (like ;interior) in any program, pick a log in the quick picker, or jot it on the call pad, and the whole entry is pasted where you were or filled straight into the iTrak daily log.",
            "It also clears Alert Grid, opens and signs in to your programs at the start of a shift, keeps a shift journal and counts the time it saves you.",
            "Everything stays on this PC (and in a team folder, if you pick one). Passwords are kept in Windows Credential Manager, never in a file. Nothing is sent anywhere.",
            KeyHook.On ? "Typed code words are on." : "Typed code words are off right now (the button at the bottom left turns them on).",
        })
        {
            var t = Ui.Text(line, 14);
            t.Margin = new Thickness(0, 0, 0, 10);
            what.Children.Add(t);
        }
        page.Children.Add(Ui.Section("What this is", what));

        var files = new StackPanel();
        AddPath(files, "Your settings", d.Paths.Settings);
        AddPath(files, "Templates", d.Paths.Templates);
        AddPath(files, "Time saved (this PC)", d.Paths.TimeSaved);
        foreach (var folder in d.Paths.JournalFolders)
            AddPath(files, "Shift journal", folder);
        page.Children.Add(Ui.Section("Where your files are", files));

        var lic = Ui.Text("© Jakob Blair Vanness. All rights reserved. See LICENCE.txt.", 13, brush: "TextDim");
        page.Children.Add(Ui.Card(lic));
        return page;
    }

    private static void AddPath(Panel p, string label, string path)
    {
        var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
        var found = File.Exists(path) || Directory.Exists(path);
        var state = Ui.Text(found ? "found" : "not found", 12.5, FontWeights.SemiBold, found ? "Accent" : "Amber", wrap: false);
        DockPanel.SetDock(state, Dock.Right);
        row.Children.Add(state);
        var l = Ui.Text(label, 13.5, wrap: false);
        l.Width = 170;
        DockPanel.SetDock(l, Dock.Left);
        row.Children.Add(l);
        row.Children.Add(Ui.Text(path, 13, brush: "TextDim", wrap: false));
        p.Children.Add(row);
    }
}
