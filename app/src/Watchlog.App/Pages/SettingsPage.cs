using System.Windows;
using System.Windows.Controls;
using Watchlog.Core;

namespace Watchlog.App.Pages;

/// <summary>
/// Settings (the Start / end of shift, Alert Grid, Updates and General tabs of
/// ShowSettings in Watchlog.ahk). Same settings.ini keys, so your Watchlog sees
/// every change. Only the boxes you changed are written, so a setting you never
/// touched keeps following the team default. Logins and the shared templates
/// file come in the next piece.
/// </summary>
public sealed class SettingsPage : IPage
{
    public event EventHandler? Changed { add { } remove { } }
    public bool AutoRefresh => false;

    private sealed record Item(string Section, string Key, string Default);

    private static readonly string[] SaveModes = { "full", "counts", "off" };
    private static readonly string[] SaveNames = { "Save each log's time, name and text", "Save only the time and template name", "Don't keep a shift journal" };
    private static readonly int[] KeepDays = { 7, 14, 30, 60, 90, 365, 0 };
    private static readonly string[] KeepNames = { "7 days", "14 days", "30 days", "60 days", "90 days", "1 year", "Never" };

    public UIElement Build(AppData d, MainWindow window)
    {
        var page = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
        page.Children.Add(Ui.Header("Settings", "Nothing changes until you press Save. Settings are kept for you on this PC (settings.ini in your Watchlog folder)."));

        var saves = new List<Action>();      // each writes what changed
        string Cfg(string s, string k, string def) => d.Cfg(s, k, def).Trim();
        bool Yes(string s, string k, string def) => Cfg(s, k, def).ToLowerInvariant() is not ("no" or "off" or "0" or "false" or "");
        var ini = WinIniStore.Instance;
        var file = d.Paths.Settings;

        CheckBox YesBox(StackPanel into, string text, string s, string k, string def)
        {
            var was = Yes(s, k, def);
            var c = Ui.Check(text, was);
            into.Children.Add(c);
            saves.Add(() => { if ((c.IsChecked == true) != was) ini.Write(file, s, k, c.IsChecked == true ? "yes" : "no"); });
            return c;
        }

        TextBox TextBoxFor(StackPanel into, string label, string s, string k, string def, string? help = null, bool multi = false, double width = 0)
        {
            var was = Cfg(s, k, def);
            var t = Ui.Input(was, multi);
            if (width > 0)
            {
                t.Width = width;
                t.HorizontalAlignment = HorizontalAlignment.Left;
            }
            into.Children.Add(Ui.Field(label, t, help));
            saves.Add(() => { if (t.Text.Trim() != was) ini.Write(file, s, k, t.Text.Trim()); });
            return t;
        }

        // ---- Start / end of shift
        var shift = new StackPanel();
        YesBox(shift, "Then sign in to the programs it opened with my saved logins (asks first)", "StartOfShift", "SignIn", "yes");
        YesBox(shift, "Then put my windows back where I saved them", "Layout", "AfterStart", "no");
        TextBoxFor(shift, "Wait for the programs for up to (seconds, 20 or more)", "Paths", "LaunchWait", "20", width: 100);
        TextBoxFor(shift, "The page Start of shift opens in Edge (Citrix Receiver)", "Paths", "CitrixUrl", "https://apps.gcgaming.com/Citrix/GCGCWeb/");
        TextBoxFor(shift, "The iTrak facial rec page Start of shift opens first (blank = don't open it)", "Paths", "FaceUrl", "https://itrakappprod.olgnetwork.ca/iTrak/login.aspx");
        TextBoxFor(shift, "End of shift logs out of SDS, then closes these programs (separate them with commas)", "EndOfShift", "Close",
            "outlook.exe, olk.exe, ms-teams.exe, Teams.exe, javaw.exe, CMPDesktop.exe, wfica32.exe, Spotify.exe, msedge.exe, explorer.exe", multi: true);
        TextBoxFor(shift, "Sign back into SDS by itself this many minutes after I sign in (0 = off, SDS logs out after an hour so 62)", "SDS", "ResignMinutes", "62", width: 100);
        YesBox(shift, "Beep when a log-in-again reminder pops up", "Reminder", "Beep", "no");
        page.Children.Add(Ui.Section("Start and end of shift", shift));

        // ---- Alert Grid
        var ag = new StackPanel();
        YesBox(ag, "Plain Caps Lock clears the alerts too (needs the Caps Lock guard on)", "AlertGrid", "CapsLockClears", "no");
        TextBoxFor(ag, "Wait between clicks (milliseconds; 40 is normal, raise it if a clear misses a step)", "AlertGrid", "Pause", "40", width: 100);
        var teach = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        teach.Children.Add(Ui.MakeButton("Teach Alert Grid the clicks", (_, _) => AlertGrid.TeachClicks()));
        teach.Children.Add(Ui.MakeButton("Teach iTrak's new daily log click", (_, _) => ITrak.TeachClick()));
        teach.Children.Add(Ui.MakeButton("Teach the daily log fields", (_, _) => ITrak.TeachFields()));
        ag.Children.Add(teach);
        ag.Children.Add(Ui.Text("Each is done once per PC (or once for the team: tray > Alert Grid or iTrak > Share my setup with the team). The rest of the iTrak spots are in the tray under iTrak.", 12.5, brush: "TextDim"));
        page.Children.Add(Ui.Section("Alert Grid", ag));

        // ---- Updates
        var up = new StackPanel();
        TextBoxFor(up, "My own update folder (blank = the team folder)", "Updates", "Folder", "",
            "When a newer Watchlog is put in the team folder, every PC offers to update. A folder of your own lets you try a new version before the team.");
        page.Children.Add(Ui.Section("Updates", up));

        // ---- General
        var gen = new StackPanel();
        var modeWas = Array.IndexOf(SaveModes, Cfg("Journal", "Save", "full").ToLowerInvariant());
        var mode = new ComboBox { SelectedIndex = Math.Max(0, modeWas), Width = 340, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var n in SaveNames)
            mode.Items.Add(n);
        gen.Children.Add(Ui.Field("Shift journal", mode));
        saves.Add(() => { if (mode.SelectedIndex != Math.Max(0, modeWas)) ini.Write(file, "Journal", "Save", SaveModes[mode.SelectedIndex]); });

        int.TryParse(Cfg("Journal", "KeepDays", "30"), out var keep0);
        var days = KeepDays.ToList();
        var names = KeepNames.ToList();
        if (!days.Contains(keep0))
        {
            days.Insert(0, keep0);
            names.Insert(0, keep0 + " days");
        }
        var keep = new ComboBox { SelectedIndex = days.IndexOf(keep0), Width = 160, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var n in names)
            keep.Items.Add(n);
        gen.Children.Add(Ui.Field("Delete shift files after", keep));
        saves.Add(() => { if (days[keep.SelectedIndex] != keep0) ini.Write(file, "Journal", "KeepDays", days[keep.SelectedIndex].ToString()); });

        var caps = Ui.Check("Caps Lock guard: plain Caps Lock can't turn it on by accident (Shift+Caps Lock does), red tag while it's on", CapsGuard.On);
        gen.Children.Add(caps);
        var capsWas = CapsGuard.On;
        saves.Add(() => { if ((caps.IsChecked == true) != capsWas) CapsGuard.Set(caps.IsChecked == true); });

        var start = Ui.Check("Start Watchlog when I sign in to Windows", Startup.IsOn());
        gen.Children.Add(start);
        var startWas = Startup.IsOn();
        saves.Add(() => { if ((start.IsChecked == true) != startWas) Startup.Set(start.IsChecked == true); });

        var dark = Ui.Check("Dark look", Theme.IsDark);
        gen.Children.Add(dark);
        var darkWas = Theme.IsDark;
        saves.Add(() => { if ((dark.IsChecked == true) != darkWas) { ini.Write(file, "Look", "Dark", dark.IsChecked == true ? "yes" : "no"); Theme.Apply(dark.IsChecked == true); } });
        page.Children.Add(Ui.Section("General", gen));

        var status = Ui.Text("", 13, brush: "TextDim");
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 24) };
        buttons.Children.Add(Ui.MakeButton("Save", (_, _) =>
        {
            try
            {
                foreach (var s in saves)
                    s();
                Hands.Data = AppData.Load();
                Hands.Activity("Settings saved (new app)");
                status.Text = "Saved.";
            }
            catch (Exception ex)
            {
                status.Text = "Couldn't save: " + ex.Message;
            }
        }, on: true));
        buttons.Children.Add(Ui.MakeButton("Cancel", (_, _) => window.GoTo("home")));
        page.Children.Add(buttons);
        page.Children.Add(status);
        return page;
    }
}
