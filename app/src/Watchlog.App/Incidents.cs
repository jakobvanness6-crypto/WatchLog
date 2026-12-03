using System.IO;
using System.Windows;
using System.Windows.Controls;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// Incident reports (batch 3 of the move; was IncidentWins, LoadIncidents,
/// IncidentLoad, ShowIncidentPick, IncidentForm and IncidentRun in Watchlog.ahk).
/// Ctrl+Alt+Shift+N: pick a report from incidents.txt, fill in its boxes, then
/// either fill the Incident File that is already open, or click Create
/// Incident in the open daily log and fill the new Incident File. Stops
/// before anything is clicked when a spot is outside its window.
/// </summary>
internal static class Incidents
{
    private static AppData D => Hands.Data;
    private static string ITrakFile => Path.Combine(D.Paths.Data, "itrak.ini");
    private static IIniStore Ini => WinIniStore.Instance;

    /// <summary>Incident File fields in the order they are typed (same as the AHK IncidentFields).</summary>
    private static readonly string[] Fields = { "Type", "Specific", "Category", "Risk", "Custom3", "Brief", "Secondary" };

    private static readonly Dictionary<string, string> Names = new()
    {
        ["Type"] = "Incident Type", ["Specific"] = "Specific", ["Category"] = "Category", ["Risk"] = "Risk",
        ["Custom3"] = "Custom 3", ["Brief"] = "Executive Brief", ["Secondary"] = "Secondary Operator",
    };

    private static bool _open;

    public static void Show()
    {
        if (_open)
            return;
        var act = Native.GetForegroundWindow();
        var incWins = IncidentWins();
        IntPtr incWin = incWins.Contains(act) ? act : IntPtr.Zero;
        IntPtr dl = IntPtr.Zero;
        if (incWin == IntPtr.Zero)
        {
            var ents = ITrak.EntryWins();
            dl = ents.Contains(act) ? act : ents.FirstOrDefault();
            if (dl == IntPtr.Zero)
            {
                Toast.Box("Open the daily log the incident belongs to first (the Daily Log Entry window), then press Ctrl+Alt+Shift+N again.", "Incident report");
                return;
            }
        }
        var list = Load(out var problem);
        if (list.Count == 0)
        {
            Toast.Box((problem != "" ? problem : "incidents.txt has no reports in it.")
                + "\n\nEach report is one line:\nName = Incident Type | Specific | Category | Risk | Executive Brief", "Incident report");
            return;
        }
        System.Windows.Application.Current.Dispatcher.Invoke(() => Picker(list, dl, incWin, problem));
    }

    /// <summary>The Incident File windows (ahk_exe wfica32.exe by default).</summary>
    public static List<IntPtr> IncidentWins() =>
        Hands.Windows(D.Cfg("ITrak", "IncidentWindow", "Incident File ahk_exe wfica32.exe").Trim());

    /// <summary>The reports in incidents.txt (Name = text, five parts after the =).</summary>
    public static List<Report> Load(out string problem)
    {
        var list = new List<Report>();
        problem = "";
        var file = Path.Combine(D.Paths.Home, "incidents.txt");
        if (!File.Exists(file))
        {
            problem = "incidents.txt isn't there. Copy it from the Watchlog zip into\n" + D.Paths.Home + "\n(beside templates.txt).";
            return list;
        }
        string text;
        try
        {
            text = File.ReadAllText(file);
        }
        catch (IOException)
        {
            problem = "Couldn't open incidents.txt (OneDrive may not be running).";
            return list;
        }
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line == "" || line.StartsWith('#'))
                continue;
            int eq = line.IndexOf('=');
            if (eq < 0)
                continue;
            var name = line[..eq].Trim();
            var right = line[(eq + 1)..].Trim();
            if (name == "" || right.Split('|').Length < 5)
            {
                problem += $"incidents.txt: \"{line[..Math.Min(40, line.Length)]}...\" needs 5 parts: Type | Specific | Category | Risk | Executive Brief\n";
                continue;
            }
            list.Add(new Report(name, right));
        }
        return list;
    }

    /// <summary>The taught spots, or null when they haven't been taught on this PC.</summary>
    public static Dictionary<string, int>? LoadSpots()
    {
        var c = new Dictionary<string, int>();
        foreach (var k in new[] { "CreateX", "CreateY", "DW", "DH", "W", "H" })
        {
            if (!int.TryParse(Ini.Read(ITrakFile, "Incident", k).Trim(), out var v))
                return null;
            c[k] = v;
        }
        foreach (var k in Fields)
            foreach (var ax in new[] { "X", "Y" })
            {
                if (!int.TryParse(Ini.Read(ITrakFile, "Incident", k + ax).Trim(), out var v))
                    return null;
                c[k + ax] = v;
            }
        return c;
    }

    private static void Picker(List<Report> list, IntPtr dl, IntPtr incWin, string problem)
    {
        _open = true;
        var win = new Window
        {
            Title = "Incident report",
            Width = 460, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, Topmost = true,
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI"), FontSize = 14,
        };
        var panel = new StackPanel { Margin = new Thickness(14) };
        var hint = incWin != IntPtr.Zero
            ? "Fills the Incident File in front. Type the first letters, then Enter."
            : "Opens an incident from the daily log and fills it in. Type the first letters, then Enter.";
        panel.Children.Add(new TextBlock { Text = hint, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        var box = new TextBox();
        var lb = new ListBox { Height = Math.Min(Math.Max(list.Count, 3), 10) * 24 };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        var next = new Button { Content = "Next", Style = (Style)Application.Current.Resources["PillOn"], Width = 100, IsDefault = true, Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = "Cancel", Style = (Style)Application.Current.Resources["PlainButton"], Width = 100, IsCancel = true };
        buttons.Children.Add(next);
        buttons.Children.Add(cancel);
        panel.Children.Add(box);
        panel.Children.Add(lb);
        panel.Children.Add(buttons);
        win.Content = panel;

        List<Report> shown = new();
        void Refill()
        {
            var typed = box.Text.Trim().ToLowerInvariant();
            shown = list.Where(r => typed == "" || r.Name.ToLowerInvariant().StartsWith(typed, StringComparison.Ordinal)).ToList();
            shown.AddRange(list.Where(r => typed != "" && !r.Name.ToLowerInvariant().StartsWith(typed, StringComparison.Ordinal)
                && r.Name.ToLowerInvariant().Contains(typed, StringComparison.Ordinal)));
            lb.Items.Clear();
            foreach (var r in shown)
                lb.Items.Add(r.Name);
            if (lb.Items.Count > 0)
                lb.SelectedIndex = 0;
        }

        box.TextChanged += (_, _) => Refill();
        box.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.Down && lb.Items.Count > 0)
            {
                lb.SelectedIndex = Math.Min(lb.Items.Count - 1, lb.SelectedIndex + 1);
                e.Handled = true;
            }
            else if (e.Key == System.Windows.Input.Key.Up && lb.Items.Count > 0)
            {
                lb.SelectedIndex = Math.Max(0, lb.SelectedIndex - 1);
                e.Handled = true;
            }
        };
        void Close()
        {
            _open = false;
            win.Close();
        }
        cancel.Click += (_, _) => Close();
        win.Closed += (_, _) => _open = false;
        next.Click += (_, _) =>
        {
            int i = lb.SelectedIndex;
            if (i < 0 || i >= shown.Count)
                return;
            var r = shown[i];
            Close();
            Form(r, dl, incWin);
        };
        Refill();
        win.Show();
        box.Focus();
        if (problem != "")
            Toast.Show(problem, 5000);
    }

    /// <summary>Asks for the report's boxes and Custom 3 when it isn't known, then runs it.</summary>
    private static void Form(Report r, IntPtr dl, IntPtr incWin)
    {
        var ctx = new FormContext();
        var fields = Forms.ParseFields(r.Text, ctx);
        string reference = ITrak.LastRun?.Reference ?? "";
        if (fields.Count == 0 && reference != "")
        {
            Runner.OnHands(() => Run(r, Forms.FillTemplate(r.Text, fields, new List<string>()), reference, dl, incWin));
            return;
        }
        var win = new Window
        {
            Title = "Incident: " + r.Name,
            Width = 460, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, Topmost = true,
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI"), FontSize = 14,
        };
        var panel = new StackPanel { Margin = new Thickness(14) };
        var ctrls = new List<Func<string>>();
        foreach (var f in fields)
        {
            panel.Children.Add(new TextBlock { Text = f.Label, Margin = new Thickness(0, 8, 0, 2) });
            if (f.Items is { Count: > 0 })
            {
                var cb = new ComboBox { IsEditable = f.Kind != "list" };
                foreach (var it in f.Items)
                    cb.Items.Add(it);
                int pick = f.Choose ?? 1;
                cb.Text = f.Items.Count >= pick && pick > 0 ? f.Items[pick - 1] : "";
                panel.Children.Add(cb);
                ctrls.Add(() => cb.Text);
            }
            else
            {
                var tb = new TextBox { Text = f.Default ?? "" };
                panel.Children.Add(tb);
                ctrls.Add(() => tb.Text);
            }
        }
        panel.Children.Add(new TextBlock { Text = "Custom 3 (the daily log's Reference; empty = you type it)", Margin = new Thickness(0, 8, 0, 2) });
        var refBox = new TextBox { Text = reference };
        panel.Children.Add(refBox);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        var ok = new Button { Content = "Fill it in", Style = (Style)Application.Current.Resources["PillOn"], Width = 100, IsDefault = true, Margin = new Thickness(8, 0, 0, 0) };
        var cancel = new Button { Content = "Cancel", Style = (Style)Application.Current.Resources["PlainButton"], Width = 100, IsCancel = true };
        buttons.Children.Add(cancel);
        buttons.Children.Add(ok);
        panel.Children.Add(buttons);
        win.Content = panel;
        cancel.Click += (_, _) => win.Close();
        ok.Click += (_, _) =>
        {
            var vals = ctrls.Select(c => c()).ToList();
            var outText = Forms.FillTemplate(r.Text, fields, vals);
            var cr = refBox.Text.Trim();
            win.Close();
            Runner.OnHands(() => Run(r, outText, cr, dl, incWin));
        };
        win.Show();
    }

    /// <summary>Clicks and types the report into the Incident File (runs on the hands thread).</summary>
    private static void Run(Report r, string output, string reference, IntPtr dl, IntPtr incWin)
    {
        var sp = LoadSpots();
        if (sp is null)
        {
            Toast.Box("The incident report spots haven't been taught on this PC yet.\n\nOpen a daily log, then tray > iTrak > Teach the incident report spots.", "Incident report");
            return;
        }
        var parts = output.Split('|').Select(p => p.Trim()).ToArray();
        var brief = parts.Length > 4 ? string.Join("|", parts.Skip(4)) : "";
        var vals = new Dictionary<string, string>
        {
            ["Type"] = parts.Length > 0 ? parts[0] : "",
            ["Specific"] = parts.Length > 1 ? parts[1] : "",
            ["Category"] = parts.Length > 2 ? parts[2] : "",
            ["Risk"] = parts.Length > 3 ? parts[3] : "",
            ["Custom3"] = reference,
            ["Brief"] = brief.Trim(),
            ["Secondary"] = "",
        };
        int pause = Hands.SpeedMs("ITrak", "Pause", 300, 80);
        var (ox, oy) = Hands.Mouse();
        long keys = 0;
        int clicks = 0;
        if (incWin == IntPtr.Zero)
        {
            Hands.Activate(dl, 3000);
            Thread.Sleep(200);
            if (!Hands.Spot(dl, sp["CreateX"], sp["CreateY"], sp["DW"], sp["DH"], out var cx, out var cy) || !Hands.OnScreen(cx, cy))
            {
                Toast.Show("The daily log is too small for the Create Incident spot (or off the screen). Stopped.", 4000);
                Hands.Activity($"Incident {r.Name}: Create Incident spot outside the daily log window");
                return;
            }
            var before = IncidentWins();
            Hands.ClickAt(cx, cy);
            clicks++;
            int wait = int.TryParse(D.Cfg("ITrak", "IncidentWait", "10000").Trim(), out var w) ? w : 10000;
            var deadline = Environment.TickCount64 + wait;
            while (incWin == IntPtr.Zero && Environment.TickCount64 < deadline)
            {
                incWin = IncidentWins().FirstOrDefault(h => !before.Contains(h));
                if (incWin == IntPtr.Zero)
                    Thread.Sleep(30);
            }
            if (incWin == IntPtr.Zero)
            {
                Hands.ClickAt(ox, oy);
                Toast.Show("The Incident File window didn't open. Nothing was filled in.", 4000);
                Hands.Activity($"Incident {r.Name}: no new Incident File window within {wait} ms");
                return;
            }
            Thread.Sleep(Hands.SpeedMs("ITrak", "IncidentSettle", 900, 250));
        }
        if (!Hands.Activate(incWin, 3000))
        {
            Toast.Show("Couldn't bring the Incident File to the front. Nothing was filled in.", 4000);
            return;
        }
        int w0 = sp["W"], h0 = sp["H"];
        foreach (var k in Fields)
        {
            if (k != "Secondary" && vals[k] == "")
                continue;
            if (!Hands.Spot(incWin, sp[k + "X"], sp[k + "Y"], w0, h0, out var x, out var y) || !Hands.OnScreen(x, y))
            {
                Toast.Show($"The Incident File is too small for the {Names[k]} spot. Stopped.", 4000);
                Hands.Activity($"Incident {r.Name}: stopped before {k} (spot outside the window)");
                return;
            }
            if (Native.GetForegroundWindow() != incWin)
            {
                Toast.Show($"iTrak lost the front. Stopped before {Names[k]}.", 3000);
                Hands.Activity($"Incident {r.Name}: stopped before {k} (window lost the front)");
                return;
            }
            Hands.ClickAt(x, y);
            clicks++;
            Thread.Sleep(pause);
            if (k == "Secondary")
                break; // the cursor waits there for your supervisor
            if (k == "Brief")
            {
                Hands.Paste(vals[k], true);
                keys += vals[k].Length + 1;
            }
            else if (k == "Custom3")
            {
                Native.TypeText(vals[k]);
                Native.PressKey(0x0D);
                keys += vals[k].Length + 1;
            }
            else
            {
                Native.TypeText(vals[k]);
                Thread.Sleep(Hands.SpeedMs("ITrak", "IncidentPick", 250, 120));
                Native.PressKey(0x0D);
                keys += 5;
                if (k == "Type")
                    Thread.Sleep(Hands.SpeedMs("ITrak", "IncidentType", 400, 150));
            }
            Thread.Sleep(Hands.SpeedMs("ITrak", "IncidentGap", 150, 50));
        }
        Hands.ClickAt(ox, oy);
        Toast.Show("Incident filled in: type your supervisor in Secondary Operator, set the dates, check it and Save.", 5000);
        Hands.Activity($"Incident {r.Name}: filled in ({keys} keystrokes and {clicks} clicks counted as saved)");
        Runner.Count("log", keys, "Incident: " + r.Name, clicks);
        Runner.WriteJournal("Incident: " + r.Name,
            $"Incident Type: {vals["Type"]}\nSpecific: {vals["Specific"]}\nCategory: {vals["Category"]}\nRisk: {vals["Risk"]}\nCustom 3: {vals["Custom3"]}\nExecutive Brief: {vals["Brief"]}",
            keys);
    }

    public sealed record Report(string Name, string Text);
}
