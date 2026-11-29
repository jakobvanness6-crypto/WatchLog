using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Watchlog.App;

/// <summary>
/// Backups (BackupSources, BackupInto, DailyBackup, BackupNow and ShowRestore in
/// Watchlog.ahk). Same folder and file names as your Watchlog, so a backup made
/// by either program can be restored by the other. Passwords are never in it.
/// </summary>
internal static class Backups
{
    private static string Home => Hands.Data.Paths.Home;
    private static string Data => Hands.Data.Paths.Data;
    private static string Root => Path.Combine(Data, "Backups");

    public static List<(string Path, string Name)> Sources()
    {
        var list = new List<(string, string)>();
        foreach (var n in new[] { "templates.txt", "my-templates.txt", "settings.ini", "autocorrect.txt", "picker pins.txt", "remembered.ini" })
            if (File.Exists(Path.Combine(Home, n)))
                list.Add((Path.Combine(Home, n), "home - " + n));
        if (Directory.Exists(Data))
            foreach (var f in Directory.GetFiles(Data, "*.ini"))
                list.Add((f, "data - " + Path.GetFileName(f)));
        return list;
    }

    /// <summary>Copies them into Backups\&lt;folder&gt;. Returns the number copied.</summary>
    public static int Into(string folder)
    {
        int n = 0;
        try
        {
            var dir = Path.Combine(Root, folder);
            Directory.CreateDirectory(dir);
            foreach (var (path, name) in Sources())
            {
                try
                {
                    File.Copy(path, Path.Combine(dir, name), true);
                    n++;
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return n;
    }

    /// <summary>Once a day (the first start of the day): keeps the last 14 backup folders.</summary>
    public static void Daily()
    {
        try
        {
            var today = DateTime.Now.ToString("yyyy-MM-dd");
            if (Directory.Exists(Path.Combine(Root, today)))
                return;
            int n = Into(today);
            Hands.Activity($"Backup of {n} settings and template files made ({today}) (new app)");
            var names = Names();
            for (int i = 0; i < names.Count - 14; i++)
                Directory.Delete(Path.Combine(Root, names[i]), true);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>Backup folder names, oldest first (they start with the date).</summary>
    private static List<string> Names() =>
        Directory.Exists(Root) ? Directory.GetDirectories(Root).Select(Path.GetFileName).Where(n => n is not null).Select(n => n!).OrderBy(n => n, StringComparer.Ordinal).ToList() : new();

    public static void Now()
    {
        int n = Into(DateTime.Now.ToString("yyyy-MM-dd HHmmss") + " (made by hand)");
        Hands.Activity("Backup made by hand: " + n + " files (new app)");
        Toast.Box($"Backed up {n} files (your templates, settings, autocorrect list and the taught clicks).\n\nPasswords are not in it: Windows keeps those.", "Watchlog backup");
    }

    public static void Restore()
    {
        var names = Names();
        if (names.Count == 0)
        {
            Toast.Box("There are no backups yet. One is made the first time Watchlog starts each day.", "Watchlog restore");
            return;
        }
        names.Reverse();
        var win = new Window
        {
            Title = "Restore from a backup", Width = 460, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, Topmost = true, FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
        };
        win.SetResourceReference(Window.BackgroundProperty, "Surface");
        var p = new StackPanel { Margin = new Thickness(18) };
        p.Children.Add(Ui.Text("Pick a backup. Your templates, settings, autocorrect list and taught clicks go back to how they were then. What you have now is backed up first, so this can be undone.", 13.5));
        var lb = new ListBox { Height = 220, Margin = new Thickness(0, 12, 0, 12) };
        foreach (var n in names)
            lb.Items.Add(n);
        lb.SelectedIndex = 0;
        p.Children.Add(lb);
        var bar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        bar.Children.Add(Ui.MakeButton("Restore", (_, _) =>
        {
            if (lb.SelectedItem is not string pick)
                return;
            win.Close();
            if (MessageBox.Show($"Restore the backup {pick}?", "Watchlog restore", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
                return;
            Into(DateTime.Now.ToString("yyyy-MM-dd HHmmss") + " (before restore)");
            int n = 0;
            foreach (var f in Directory.GetFiles(Path.Combine(Root, pick)))
            {
                var name = Path.GetFileName(f);
                string dest;
                if (name.StartsWith("home - ", StringComparison.Ordinal))
                    dest = Path.Combine(Home, name[7..]);
                else if (name.StartsWith("data - ", StringComparison.Ordinal))
                    dest = Path.Combine(Data, name[7..]);
                else
                    continue;
                try
                {
                    File.Copy(f, dest, true);
                    n++;
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            Hands.Data = AppData.Load();
            Hands.Activity($"Restored {n} files from the backup {pick} (new app)");
            Toast.Box($"Restored {n} files. Your Watchlog picks them up by itself; close and reopen this app to see them here.", "Watchlog restore");
        }, on: true));
        bar.Children.Add(Ui.MakeButton("Cancel", (_, _) => win.Close()));
        p.Children.Add(bar);
        win.Content = p;
        win.Show();
    }
}
