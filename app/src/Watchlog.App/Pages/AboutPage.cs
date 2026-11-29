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
        page.Children.Add(Ui.Header("About Watchlog", "Watchlog " + version + ", the new app (Stage 1 of the move from AutoHotkey)"));

        var what = new StackPanel();
        foreach (var line in new[]
        {
            "This is the first piece of the new Watchlog: a proper Windows app that will take over from the AutoHotkey version one part at a time.",
            "It reads what your current Watchlog saves: time saved, the shift count, your templates and the shift journal. Logs picked in the quick picker are made here: the form, the paste where you were, and the iTrak daily log fill using the spots you taught Watchlog. Time saved and the shift journal go into the same files as before.",
            "The Templates page can change your templates when you press Save: only the lines you changed are rewritten, a copy of the file is kept first (template backups, the last 20), and Watchlog picks up the change by itself.",
            KeyHook.On
                ? "Typed code words are made here too (the button on the left gives them back). Your Watchlog's own code words are parked while this app is open (the count sheet and the Alert Grid clear are still done by it)."
                : "Your current Watchlog keeps doing everything it does today. Nothing is switched off until you click Take over typed code words on the left.",
        })
        {
            var t = Ui.Text(line, 14);
            t.Margin = new Thickness(0, 0, 0, 10);
            what.Children.Add(t);
        }
        page.Children.Add(Ui.Section("What this is", what));

        var files = new StackPanel();
        AddPath(files, "Your settings", d.Paths.Settings);
        AddPath(files, "Time saved (this PC)", d.Paths.TimeSaved);
        foreach (var folder in d.Paths.JournalFolders)
            AddPath(files, "Shift journal", folder);
        page.Children.Add(Ui.Section("What it reads", files));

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
