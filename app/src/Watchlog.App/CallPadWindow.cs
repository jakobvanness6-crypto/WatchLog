using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>The call pad's text and earlier calls this shift (this PC only, wiped after 14 hours).</summary>
internal static class PadState
{
    public static PadCall Current = new();
    public static List<PadCall> History = new();
    /// <summary>When the pad was last typed in (forms only use a call jotted in the last 90 minutes).</summary>
    public static long Stamp;
    private static bool _loaded;

    private static string PadFile => Path.Combine(Hands.Data.Paths.Data, "call pad.txt");
    private static string HistFile => Path.Combine(Hands.Data.Paths.Data, "call pad history.txt");

    public static void Load()
    {
        if (_loaded)
            return;
        _loaded = true;
        try
        {
            var (cur, hist, written) = CallPadFiles.Load(PadFile, HistFile, DateTime.Now);
            Current = cur;
            History = hist;
            Stamp = written is { } w ? Environment.TickCount64 - (long)(DateTime.Now - w).TotalMilliseconds : 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Hands.Activity("Call pad not read: " + ex.Message);
        }
    }

    public static void Save()
    {
        try
        {
            CallPadFiles.Save(PadFile, HistFile, Current, History);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Hands.Activity("Call pad not saved: " + ex.Message);
        }
    }

    /// <summary>The current call goes on the list of earlier calls (if there is one), 8 at most.</summary>
    public static void Push()
    {
        if (Current.Text.Trim() == "")
            return;
        History.Insert(0, new PadCall { Start = Current.Start != "" ? Current.Start : "--:--", Text = Current.Text, Keys = Current.Keys });
        while (History.Count > 8)
            History.RemoveAt(History.Count - 1);
    }

    /// <summary>A log that used the call went in: the call moves to Earlier calls and the pad is empty.</summary>
    public static void CallUsed()
    {
        Push();
        Current = new PadCall();
        Save();
        CallPadWindow.Instance?.Cleared();
    }

    /// <summary>What the pad can fill in a form now, or null (nothing on it, or older than 90 minutes).</summary>
    public static PadHints? HintsNow(IReadOnlyList<string>? tables)
    {
        Load();
        if (Current.Text.Trim() == "" || Environment.TickCount64 - Stamp > 5400000)
            return null;
        var h = CallPad.Hints(Current.Text, tables);
        return h.Any ? h : null;
    }
}

/// <summary>
/// The call pad in the new look (ShowCallPad in Watchlog): type while you
/// talk, the time is stamped at your first key. Ctrl+Enter makes the log:
/// a code word first (fill 205 5.5, jack c2102 11421.11 w3 cash...) runs it
/// now; otherwise pick the log in the quick picker and its form is filled
/// from the pad.
/// </summary>
public sealed class CallPadWindow : Window
{
    public static CallPadWindow? Instance;

    private readonly TextBox _pad;
    private readonly TextBlock _stamp;
    private readonly DispatcherTimer _saveTimer = new() { Interval = TimeSpan.FromMilliseconds(700) };
    private IntPtr _target;
    private bool _loading;

    public static void Toggle(IntPtr target)
    {
        PadState.Load();
        Instance ??= new CallPadWindow();
        var w = Instance;
        if (w.IsVisible && w.IsActive)
        {
            w.HidePad();
            return;
        }
        if (target != IntPtr.Zero && target != new System.Windows.Interop.WindowInteropHelper(w).Handle)
            w._target = target;
        w.Show();
        w.Activate();
        w._pad.Focus();
        w._pad.CaretIndex = w._pad.Text.Length;
    }

    private CallPadWindow()
    {
        Title = "Call pad";
        Width = 540;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStyle = WindowStyle.ToolWindow;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
        SetResourceReference(BackgroundProperty, "Surface");

        var root = new StackPanel { Margin = new Thickness(18, 14, 18, 16) };
        Content = root;
        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        var earlier = Ui.MakeButton("Earlier calls this shift", (s, _) => ShowEarlier((Button)s));
        earlier.Focusable = false;
        DockPanel.SetDock(earlier, Dock.Right);
        top.Children.Add(earlier);
        _stamp = Ui.Text("", 13, brush: "TextDim");
        _stamp.VerticalAlignment = VerticalAlignment.Center;
        top.Children.Add(_stamp);
        root.Children.Add(top);

        _pad = Ui.Input(PadState.Current.Text, multiLine: true, size: 16);
        _pad.Height = 240;
        _pad.AcceptsReturn = true;
        _pad.AcceptsTab = false;
        root.Children.Add(_pad);

        var buttons = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        void Add(Button b)
        {
            b.Focusable = false;
            b.Margin = new Thickness(0, 0, 8, 6);
            buttons.Children.Add(b);
        }
        Add(Ui.MakeButton("Make a log (Ctrl+Enter)", (_, _) => MakeLog(), on: true));
        Add(Ui.MakeButton("Copy all", (_, _) => CopyAll()));
        Add(Ui.MakeButton("Paste into window", (_, _) => PasteInto()));
        Add(Ui.MakeButton("New call", (_, _) => NewCall()));
        root.Children.Add(buttons);
        root.Children.Add(Ui.Text("Esc hides the pad and keeps the text. The + key (or Ctrl+Alt+N) brings it back.", 12, brush: "TextDim"));

        ShowStamp();
        _pad.TextChanged += (_, _) => PadChanged();
        _saveTimer.Tick += (_, _) => { _saveTimer.Stop(); PadState.Save(); };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                HidePad();
            }
            else if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
            {
                e.Handled = true;
                MakeLog();
            }
        };
        Closing += (_, e) =>
        {
            e.Cancel = true;
            HidePad();
        };
    }

    private void PadChanged()
    {
        if (_loading)
            return;
        var cur = PadState.Current;
        cur.Keys += Math.Abs(_pad.Text.Length - cur.Text.Length);
        cur.Text = _pad.Text;
        PadState.Stamp = Environment.TickCount64;
        if (cur.Start == "" && cur.Text.Trim() != "")
            cur.Start = DateTime.Now.ToString("HH:mm");
        ShowStamp();
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void ShowStamp() =>
        _stamp.Text = PadState.Current.Start != "" ? "Call started " + PadState.Current.Start : "Type while you talk. The time is stamped at your first key.";

    private void SetPad(string text)
    {
        _loading = true;
        _pad.Text = text;
        _loading = false;
        ShowStamp();
    }

    /// <summary>The pad was emptied by a log that used it.</summary>
    public void Cleared()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(Cleared);
            return;
        }
        SetPad("");
    }

    private void HidePad()
    {
        _saveTimer.Stop();
        PadState.Save();
        Hide();
        if (_target != IntPtr.Zero)
        {
            var t = _target;
            Runner.OnHands(() => Hands.ReturnTo(t));
        }
    }

    private void CopyAll()
    {
        if (PadState.Current.Text.Trim() == "")
        {
            Toast.Show("Nothing on the pad yet");
            return;
        }
        try { Clipboard.SetText(Hands.Crlf(PadState.Current.Text)); } catch (System.Runtime.InteropServices.COMException) { }
        Toast.Show("Copied. Paste it with Ctrl+V.");
    }

    private void PasteInto()
    {
        var text = PadState.Current.Text;
        if (text.Trim() == "")
            return;
        _saveTimer.Stop();
        PadState.Save();
        Hide();
        var t = _target;
        Runner.OnHands(() =>
        {
            Hands.ReturnTo(t);
            Hands.Paste(text);
        });
    }

    private void NewCall()
    {
        PadState.Push();
        PadState.Current = new PadCall();
        SetPad("");
        PadState.Save();
        _pad.Focus();
    }

    private void ShowEarlier(Button anchor)
    {
        var menu = new ContextMenu { PlacementTarget = anchor, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        if (PadState.History.Count == 0)
            menu.Items.Add(new MenuItem { Header = "(no earlier calls this shift)", IsEnabled = false });
        for (int i = 0; i < PadState.History.Count; i++)
        {
            var h = PadState.History[i];
            var first = h.Text.Trim().Replace("\r", "").Replace("\n", " ");
            if (first.Length > 40)
                first = first[..40];
            int idx = i;
            var item = new MenuItem { Header = h.Start + "  " + first };
            item.Click += (_, _) =>
            {
                var old = PadState.History[idx];
                PadState.History.RemoveAt(idx);
                PadState.Push();
                PadState.Current = new PadCall { Start = old.Start, Text = old.Text, Keys = old.Keys };
                PadState.Stamp = Environment.TickCount64;
                SetPad(old.Text);
                PadState.Save();
                _pad.Focus();
            };
            menu.Items.Add(item);
        }
        menu.IsOpen = true;
    }

    /// <summary>Ctrl+Enter: a code word first on the pad runs that log now; otherwise the call waits for the log you pick.</summary>
    private void MakeLog()
    {
        var text = PadState.Current.Text;
        if (text.Trim() == "")
        {
            Toast.Show("Nothing on the pad yet");
            return;
        }
        _saveTimer.Stop();
        PadState.Save();
        try { Clipboard.SetText(Hands.Crlf(text)); } catch (System.Runtime.InteropServices.COMException) { }
        Hide();
        var target = _target;
        if (System.Text.RegularExpressions.Regex.IsMatch(text.Trim(), "^count$", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
        {
            Toast.Show("The count sheet hasn't moved to the new app yet: use your Watchlog's call pad or Ctrl+Alt+T for it.", 4000);
            return;
        }
        Hands.Data = AppData.Load();
        var set = TemplateParser.Load(Hands.Data.Paths, Hands.Data.Settings);
        var sc = CallPad.Shortcut(text, set.Templates.Select(t => t.Trigger).ToList(), Forms.ListMap(set));
        var tpl = sc is null ? null : set.Templates.FirstOrDefault(t => t.Trigger.Equals(sc.Trigger, StringComparison.OrdinalIgnoreCase));
        if (tpl is not null && Runner.CanRun(tpl))
        {
            Runner.RunTemplate(set, tpl, target, 0, Environment.TickCount64, sc!.Hints ?? PadState.HintsNow(Runner.Tables(set)), fromPad: true);
            return;
        }
        if (target != IntPtr.Zero)
            Runner.OnHands(() => Hands.ReturnTo(target));
        Toast.Show("Call saved. Now pick the log in the quick picker (Ctrl+Alt+Space) and it fills in the boxes.", 3500);
    }
}
