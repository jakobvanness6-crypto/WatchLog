using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// The count sheet (Watchlog v3.39.0): Ctrl+Alt+T stamps the next line with
/// the time now and types it where the cursor is; Ctrl+Alt+Shift+T shows the
/// sheet (stamp, skip, undo, edit, copy, Tables Buy, emergency pull, note).
/// Same count sheet.ini as your Watchlog.
/// </summary>
internal sealed class CountSheetWindow : Window
{
    private static CountSheetWindow? _win;
    private static WinIniStore Ini => WinIniStore.Instance;
    private static string File => Path.Combine(Hands.Data.Paths.Data, "count sheet.ini");
    private static string LastUsed => Path.Combine(Hands.Data.Paths.Data, "last used.ini");
    private static CountSheet Sheet = new();
    private readonly ListBox _list;

    private static void Load() => Sheet = CountSheet.Load(Ini, File, DateTime.Now);
    private static void Save()
    {
        try { Sheet.Save(Ini, File); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Hands.Activity("Count sheet couldn't be saved: " + ex.Message); }
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> Lists() =>
        Forms.ListMap(TemplateParser.Load(Hands.Data.Paths, Hands.Data.Settings));

    private static int FirstPod() => Ini.Read(File, "Sheet", "First", "2").Trim() == "1" ? 1 : 2;

    /// <summary>Start of shift clears a sheet from an earlier shift (8 hours or more).</summary>
    public static void ShiftReset()
    {
        Load();
        if (Forms.FromStamp(Sheet.Started) is { } st && Forms.HoursBetween(st, DateTime.Now) >= 8)
            Reset();
    }

    private static void Reset()
    {
        Sheet = new CountSheet();
        try { System.IO.File.Delete(File); } catch (IOException) { }
        _win?.Close();
    }

    /// <summary>Ctrl+Alt+T.</summary>
    public static void Key()
    {
        Load();
        var target = Native.GetForegroundWindow();
        if (Sheet.Lines.Count == 0)
        {
            Setup();
            return;
        }
        if (Sheet.Next() < 0)
        {
            ShowSheet();
            Toast.Show("The count sheet is finished. New count starts the next one.", 3500);
            return;
        }
        StampLine(-1, target);
    }

    /// <summary>Ctrl+Alt+Shift+T.</summary>
    public static void ShowSheet()
    {
        Load();
        if (Sheet.Lines.Count == 0)
        {
            Setup();
            return;
        }
        _win ??= new CountSheetWindow();
        _win.Refresh();
        _win.Show();
        _win.Activate();
    }

    private static bool Own(IntPtr h)
    {
        if (h == IntPtr.Zero)
            return true;
        return Hands.ExeOf(h).Equals(System.Diagnostics.Process.GetCurrentProcess().ProcessName + ".exe", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Stamps a line (-1 = the next one). With a target window it's typed there, otherwise copied.</summary>
    private static bool StampLine(int which, IntPtr target)
    {
        if (which < 0)
            which = Sheet.Next();
        if (which < 0 || which >= Sheet.Lines.Count)
            return false;
        var text = Sheet.Lines[which].Text;
        if (text.Contains("$___"))
        {
            var ans = Runner.Ask(text + "\n\nType the amount, like 70385 or 1144.005k.\nLeave it empty to fill it in later.", "Count sheet", "");
            if (ans is null)
                return false;
            var amt = CountSheet.Money(ans);
            int at = text.IndexOf("$___", StringComparison.Ordinal);
            text = text[..at] + "$" + (amt != "" ? amt : "XXX,XXX") + text[(at + 4)..];
        }
        var full = Sheet.Stamp(which, text, DateTime.Now);
        Save();
        long saved = Math.Max(full.Length - 3, 0);
        Runner.WriteJournal("Soft count step", full, saved);
        Runner.Count("log", saved, "Soft count step");
        Hands.Activity("Count sheet: line " + (Sheet.LastDone() + 1) + " of " + Sheet.Lines.Count + " stamped");
        _win?.Refresh();
        int nx = Sheet.Next();
        var after = nx >= 0 ? "Next: " + Sheet.Lines[nx].Text : "That was the last line.";
        if (!Own(target))
        {
            bool first = Sheet.LastDone() == 0;
            var nl = first || Hands.Data.Cfg("Count", "NewLine", "before").Trim() == "none" ? "" : "\n";
            Runner.OnHands(() =>
            {
                if (Native.GetForegroundWindow() != target && !(Native.IsWindow(target) && Hands.ReturnTo(target)))
                {
                    Hands.KeepOnClip(full);
                    return;
                }
                Hands.Paste(nl + full, true);
                Toast.Show(full + "\n" + after, 4000);
            });
        }
        else
        {
            try { Clipboard.SetText(full); } catch (System.Runtime.InteropServices.COMException) { }
            Hands.LeftOnClip = full;
            Toast.Show(full + "\nCopied: click at the end of the log and press Ctrl+V.\n" + after, 5000);
        }
        return true;
    }

    /// <summary>New count: tables today? which pod first?</summary>
    private static void Setup()
    {
        var lastT = Ini.Read(LastUsed, "Count", "Tables", "1").Trim();
        var lastF = Ini.Read(LastUsed, "Count", "First", "2").Trim();
        var w = new Window
        {
            Title = "Count sheet - new count", SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, Topmost = true, WindowStyle = WindowStyle.ToolWindow,
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
        };
        w.SetResourceReference(BackgroundProperty, "Surface");
        var p = new StackPanel { Margin = new Thickness(20), Width = 320 };
        p.Children.Add(Ui.Text("What are they counting today?", 14, FontWeights.SemiBold));
        var rT = new RadioButton { Content = "_Tables and slots", GroupName = "t", IsChecked = lastT != "0", Margin = new Thickness(0, 6, 0, 0) };
        var rS = new RadioButton { Content = "_Slots only", GroupName = "t", IsChecked = lastT == "0" };
        p.Children.Add(rT);
        p.Children.Add(rS);
        p.Children.Add(Ui.Text("Which pod do they start with?", 14, FontWeights.SemiBold));
        ((TextBlock)p.Children[^1]).Margin = new Thickness(0, 14, 0, 0);
        var r1 = new RadioButton { Content = "Pod _1 first", GroupName = "p", IsChecked = lastF == "1", Margin = new Thickness(0, 6, 0, 0) };
        var r2 = new RadioButton { Content = "Pod _2 first", GroupName = "p", IsChecked = lastF != "1" };
        p.Children.Add(r1);
        p.Children.Add(r2);
        foreach (var rb in new[] { rT, rS, r1, r2 })
            rb.SetResourceReference(ForegroundProperty, "Text");
        var go = Ui.MakeButton("Start", (_, _) =>
        {
            bool tables = rT.IsChecked == true;
            int first = r1.IsChecked == true ? 1 : 2;
            w.Close();
            Sheet = new CountSheet();
            Sheet.Begin(tables, first, Lists(), DateTime.Now);
            Save();
            Ini.Write(File, "Sheet", "First", first.ToString());
            Ini.Write(LastUsed, "Count", "Tables", tables ? "1" : "0");
            Ini.Write(LastUsed, "Count", "First", first.ToString());
            Hands.Activity("Count sheet started (" + (tables ? "tables and slots" : "slots only") + ", Pod " + first + " first, " + Sheet.Lines.Count + " lines)");
            ShowSheet();
            Toast.Show("Count sheet ready. In the count log, click at the end and press " + Hotkeys.LabelOf("count") + " for each line.", 5000);
        }, on: true);
        go.IsDefault = true;
        go.Margin = new Thickness(0, 16, 0, 0);
        go.HorizontalAlignment = HorizontalAlignment.Left;
        p.Children.Add(go);
        w.Content = p;
        w.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) w.Close(); };
        w.Show();
        w.Activate();
    }

    private CountSheetWindow()
    {
        Title = "Count sheet";
        Width = 680;
        Height = 560;
        WindowStyle = WindowStyle.ToolWindow;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
        SetResourceReference(BackgroundProperty, "Surface");
        var root = new DockPanel { Margin = new Thickness(16) };
        var top = Ui.Text("In iTrak: reopen the count log, click at the end of the Synopsis and press " + Hotkeys.LabelOf("count") + ". The next line is typed there with the time now. Here, Enter stamps the picked line and copies it.", 13, brush: "TextDim");
        top.Margin = new Thickness(0, 0, 0, 10);
        DockPanel.SetDock(top, Dock.Top);
        root.Children.Add(top);
        var buttons = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        DockPanel.SetDock(buttons, Dock.Bottom);
        void Add(string t, Action a, bool on = false)
        {
            var b = Ui.MakeButton(t, (_, _) => a(), on);
            b.Margin = new Thickness(0, 0, 6, 6);
            buttons.Children.Add(b);
        }
        Add("Stamp", StampIt, true);
        Add("Skip / unskip", SkipIt);
        Add("Undo last", UndoIt);
        Add("Edit...", EditIt);
        Add("Copy whole log", CopyAll);
        Add("+ Tables Buy", AddBuy);
        Add("+ Emergency pull", AddPull);
        Add("+ Note", AddNote);
        Add("New count", NewOne);
        Add("Close", Hide);
        root.Children.Add(buttons);
        _list = new ListBox { FontSize = 13.5 };
        _list.SetResourceReference(BackgroundProperty, "Surface");
        _list.SetResourceReference(ForegroundProperty, "Text");
        _list.MouseDoubleClick += (_, _) => StampIt();
        root.Children.Add(_list);
        Content = root;
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.Escape) { e.Handled = true; Hide(); }
            else if (e.Key == System.Windows.Input.Key.Enter) { e.Handled = true; StampIt(); }
        };
        Closing += (_, e) => { e.Cancel = true; Hide(); };
    }

    private void Refresh()
    {
        int nx = Sheet.Next();
        _list.Items.Clear();
        for (int i = 0; i < Sheet.Lines.Count; i++)
        {
            var l = Sheet.Lines[i];
            var state = l.State == "d" ? "done" : l.State == "s" ? "skipped" : i == nx ? "NEXT" : "";
            _list.Items.Add(new ListBoxItem
            {
                Content = $"{state,-8} {l.Time,-6} {l.Text}",
                FontFamily = new FontFamily("Consolas"),
                FontWeight = i == nx ? FontWeights.SemiBold : FontWeights.Normal,
                Opacity = l.State == "s" ? 0.55 : 1,
            });
        }
        if (nx >= 0)
        {
            _list.SelectedIndex = nx;
            _list.ScrollIntoView(_list.Items[nx]);
        }
    }

    private int Picked() => _list.SelectedIndex >= 0 && _list.SelectedIndex < Sheet.Lines.Count ? _list.SelectedIndex : -1;

    private void StampIt()
    {
        int row = Picked();
        if (row >= 0 && Sheet.Lines[row].State != "p")
            row = -1;
        if (row < 0 && Sheet.Next() < 0)
        {
            Toast.Show("Every line is done. Copy whole log, or New count.", 3000);
            return;
        }
        StampLine(row, IntPtr.Zero);
    }

    private void SkipIt()
    {
        int row = Picked();
        if (row < 0 || Sheet.Lines[row].State == "d")
            row = Sheet.Next();
        if (row < 0)
            return;
        Sheet.Lines[row].State = Sheet.Lines[row].State == "s" ? "p" : "s";
        Save();
        Refresh();
    }

    private void UndoIt()
    {
        int row = Sheet.LastDone();
        if (row < 0)
            return;
        var was = Sheet.Lines[row].Time + " - " + Sheet.Lines[row].Text;
        Sheet.Lines[row].State = "p";
        Sheet.Lines[row].Time = "";
        Save();
        Refresh();
        Hands.Activity("Count sheet: last stamp undone");
        Toast.Show("Undone here: " + was + "\nIf it's already in the log, take it out there too.", 5000);
    }

    private void EditIt()
    {
        int row = Picked();
        if (row < 0)
            return;
        var ln = Sheet.Lines[row];
        var ans = Runner.Ask(ln.State == "d" ? "Change the time or the wording of this line:" : "Change the wording of this line ($___ asks for the amount):",
            "Count sheet", ln.State == "d" ? ln.Time + " - " + ln.Text : ln.Text);
        if (ans is null || ans.Trim() == "")
            return;
        var val = ans.Trim().Replace("|", "/");
        var m = System.Text.RegularExpressions.Regex.Match(val, @"^(\d{1,2}:\d{2})\s*-\s*(.+)$");
        if (ln.State == "d" && m.Success)
        {
            ln.Time = m.Groups[1].Value;
            ln.Text = m.Groups[2].Value;
        }
        else
            ln.Text = val;
        Save();
        Refresh();
        _list.SelectedIndex = row;
    }

    private void CopyAll()
    {
        var all = Sheet.LogText();
        if (all == "")
        {
            Toast.Show("Nothing is stamped yet.");
            return;
        }
        try { Clipboard.SetText(all); } catch (System.Runtime.InteropServices.COMException) { }
        Hands.LeftOnClip = all;
        Toast.Show("The whole count log is copied. Paste it with Ctrl+V.", 3000);
    }

    private void AddBuy()
    {
        Sheet.AddNext(CountSheet.Wording("tablesbuy", Lists()).Select(t => CountSheet.FillIn(t, FirstPod(), DateTime.Now)));
        Save();
        Refresh();
        Toast.Show("Tables Buy lines added as the next ones.", 3000);
    }

    private void AddPull()
    {
        var ans = Runner.Ask("Machine of the emergency pull:", "Count sheet", "");
        if (ans is null || ans.Trim() == "")
            return;
        int at = Sheet.AddNext(new[] { "Completed emergency pull for " + ans.Trim().ToUpperInvariant() + "." });
        Save();
        StampLine(at, IntPtr.Zero);
    }

    private void AddNote()
    {
        var ans = Runner.Ask("A line of your own, stamped with the time now:", "Count sheet", "");
        if (ans is null || ans.Trim() == "")
            return;
        int at = Sheet.AddNext(new[] { ans.Trim() });
        Save();
        StampLine(at, IntPtr.Zero);
    }

    private void NewOne()
    {
        if (MessageBox.Show(this, "Clear this count sheet and start a new count?", "Count sheet", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;
        Sheet = new CountSheet();
        try { System.IO.File.Delete(File); } catch (IOException) { }
        Hide();
        Setup();
    }
}
