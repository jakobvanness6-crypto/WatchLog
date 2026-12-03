using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// A code word's form in the new look, working like Watchlog's FormPaste:
/// Tab / Shift+Tab between boxes, Enter puts it in (a daily log code word
/// fills iTrak; Shift+Enter pastes just the wording), Ctrl+Enter is Add
/// another, Esc closes it and keeps what you typed for 10 minutes.
/// </summary>
public sealed class FormWindow : Window
{
    private readonly TemplateSet _set;
    private readonly Dictionary<string, string> _closedTables;
    private readonly string _title;
    private readonly List<FormField> _fields;
    private readonly Func<IReadOnlyList<string>, string> _build;
    private readonly bool _repeat;
    private readonly bool _fill;
    private readonly IntPtr _target;
    private readonly int _trigLen;
    private readonly long _startedAt;

    private readonly List<Control?> _ctrls = new();
    private readonly List<TextBlock> _labels = new();
    private readonly List<FrameworkElement> _rows = new();
    private readonly string[] _hidden;
    private readonly List<(string Text, int Choose)> _starts = new();
    private readonly Dictionary<int, List<string>> _multi = new();
    private readonly Dictionary<int, string> _autoVals = new();
    private readonly Dictionary<int, string> _recallVals = new();
    private readonly Dictionary<int, int> _prevLen = new();
    private readonly List<string> _done = new();
    private readonly TextBox _preview;
    private readonly TextBlock _heading;
    private string _restored = "";
    private long _typed;
    private bool _busy;
    private bool _finished;
    private readonly PadHints? _hints;
    private int _padUsed;
    private List<PadRow> _padRows = new();
    private readonly HashSet<int> _padMarks = new();

    public FormWindow(TemplateSet set, FormContext ctx, string title, List<FormField> fields, Func<IReadOnlyList<string>, string> build,
        bool repeat, bool fill, IntPtr target, int trigLen, long startedAt, PadHints? hints = null)
    {
        _hints = hints;
        _set = set;
        _closedTables = ctx.Tables.Closed;
        _title = title;
        _fields = fields;
        _build = build;
        _repeat = repeat || fields.Any(f => f.Several);
        _fill = fill;
        _target = target;
        _trigLen = trigLen;
        _startedAt = startedAt;
        _hidden = new string[fields.Count];

        Title = title;
        Width = 520;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStyle = WindowStyle.ToolWindow;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
        SetResourceReference(BackgroundProperty, "Surface");
        SetResourceReference(ForegroundProperty, "Text");

        var root = new StackPanel { Margin = new Thickness(20, 16, 20, 18) };
        Content = root;
        _heading = Ui.Text(title, 18, FontWeights.SemiBold);
        _heading.Margin = new Thickness(0, 0, 0, 12);
        root.Children.Add(_heading);

        for (int i = 0; i < fields.Count; i++)
        {
            var f = fields[i];
            var label = Ui.Text(f.Key, 13, FontWeights.SemiBold);
            if (f.Hint != "")
            {
                label.Inlines.Clear();
                label.Inlines.Add(new System.Windows.Documents.Run(f.Key));
                label.Inlines.Add(new System.Windows.Documents.Run(f.Hint) { FontWeight = FontWeights.Normal, Foreground = Ui.Brush("TextDim") });
            }
            label.Margin = new Thickness(0, 0, 0, 4);
            _labels.Add(label);
            Control? c = null;
            if (f.Hidden)
            {
                _hidden[i] = "";
                _starts.Add(("", 1));
            }
            else if (f.HasItems)
            {
                var cb = new ComboBox
                {
                    IsEditable = !f.IsPickOnly,
                    IsTextSearchEnabled = f.IsPickOnly,
                    ItemsSource = f.Items,
                    FontSize = 14,
                    MaxDropDownHeight = 12 * 26,
                    Padding = new Thickness(8, 6, 8, 6),
                };
                int n = f.StartChoice;
                if (n > 0 && n <= f.Items!.Count)
                {
                    if (f.IsPickOnly)
                        cb.SelectedIndex = n - 1;
                    else
                        cb.Text = f.Items[n - 1];
                }
                c = cb;
                _starts.Add((n > 0 && n <= f.Items!.Count ? f.Items[n - 1] : "", n));
            }
            else
            {
                var tb = Ui.Input(f.Default ?? "");
                Autocorrect.Attach(tb);
                c = tb;
                _starts.Add((tb.Text, 1));
            }
            _ctrls.Add(c);
            var row = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            row.Children.Add(label);
            if (c is not null)
                row.Children.Add(c);
            if (f.Hidden)
                row.Visibility = Visibility.Collapsed;
            _rows.Add(row);
            root.Children.Add(row);
        }
        // "several" boxes start empty, so one left empty at the end is skipped
        for (int i = 0; i < fields.Count; i++)
        {
            if (!fields[i].Several)
                continue;
            _multi[i] = new List<string>();
            ClearBox(i);
            _starts[i] = ("", 0);
        }
        // boxes the call pad can fill (machine, table, amount, alert #...)
        if (hints is not null && hints.Any)
        {
            (_padUsed, _padRows) = PadFill(hints);
            if (hints.Generic)
                _padUsed = Math.Max(_padUsed, 1);
        }
        // the same form closed with Esc in the last 10 minutes: what was typed comes back,
        // unless a fresh facial rec copy is waiting (that wins over the old values)
        bool freshCopy = fields.Any(f => (f.AlertCopy || f.MatchCopy) && !string.IsNullOrEmpty(f.Default));
        if (_padUsed == 0 && !freshCopy && Runner.Cancelled is { } cx && cx.Title == title && Environment.TickCount64 - cx.At < 600000 && cx.Vals.Count == fields.Count)
        {
            for (int i = 0; i < fields.Count; i++)
                SetText(i, cx.Vals[i]);
            _restored = string.Join("\u0001", cx.Vals);
            Runner.Cancelled = null;
            Title = title + "  (what you typed before is back)";
        }

        root.Children.Add(Ui.Text("How it will look", 12, brush: "TextDim"));
        _preview = Ui.Input("", multiLine: true);
        _preview.IsReadOnly = true;
        _preview.IsTabStop = false;
        _preview.Height = 110;
        _preview.Margin = new Thickness(0, 4, 0, 10);
        _preview.SetResourceReference(TextBox.BackgroundProperty, "SurfaceAlt");
        root.Children.Add(_preview);
        if (fill)
            root.Children.Add(Ui.Text("Enter fills it in iTrak. Shift+Enter pastes just the wording here.", 12, brush: "TextDim"));

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        if (_repeat)
            buttons.Children.Add(NoTab(Ui.MakeButton("Add another (Ctrl+Enter)", (_, _) => AddAnother())));
        else
            buttons.Children.Add(NoTab(Ui.MakeButton("Cancel", (_, _) => Cancel())));
        var insert = NoTab(Ui.MakeButton("Insert", (_, _) => Submit(), on: true));
        insert.Margin = new Thickness(8, 0, 0, 0);
        buttons.Children.Add(insert);
        root.Children.Add(buttons);

        for (int i = 0; i < _ctrls.Count; i++)
        {
            int idx = i;
            switch (_ctrls[i])
            {
                case TextBox tb:
                    tb.TextChanged += (_, _) => Changed();
                    break;
                case ComboBox cb:
                    cb.SelectionChanged += (_, _) => Dispatcher.BeginInvoke(Changed);
                    cb.AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler((_, _) =>
                    {
                        if (!_fields[idx].IsPickOnly)
                            Complete(idx);
                        Changed();
                    }));
                    break;
            }
        }

        PreviewKeyDown += OnKey;
        Closing += (_, e) =>
        {
            if (!_finished)
                KeepCancelled();
        };
        Loaded += (_, _) =>
        {
            Changed();
            FirstBox()?.Focus();
            PadAfterShow();
            if (_padUsed > 0 && _hints is { Go: true } && (_hints.Expect is null || _padUsed >= _hints.Expect))
                Dispatcher.BeginInvoke(Submit);
            else if (Hands.Data.Cfg("Forms", "QuickInsert", "no").Trim().ToLowerInvariant() is "yes" or "on" or "1" or "true" && !_repeat && QuickReady())
                Dispatcher.BeginInvoke(Submit);
            else if (AutoReady())
                Dispatcher.BeginInvoke(Submit);
        };
        ContentRendered += (_, _) => Native.SetForegroundWindow(new System.Windows.Interop.WindowInteropHelper(this).Handle);
    }

    private static Button NoTab(Button b)
    {
        b.IsTabStop = false;
        b.Focusable = false;
        return b;
    }

    // ---- boxes ----
    private string GetText(int i) => _ctrls[i] switch
    {
        TextBox tb => tb.Text,
        ComboBox { IsEditable: true } cb => cb.Text ?? "",
        ComboBox cb => cb.SelectedItem as string ?? "",
        _ => _hidden[i] ?? "",
    };

    private void SetText(int i, string v)
    {
        switch (_ctrls[i])
        {
            case TextBox tb:
                tb.Text = v;
                break;
            case ComboBox { IsEditable: true } cb:
                cb.Text = v;
                break;
            case ComboBox cb:
                int at = _fields[i].Items!.FindIndex(it => it.Equals(v, StringComparison.OrdinalIgnoreCase));
                cb.SelectedIndex = v == "" ? -1 : at;
                break;
            default:
                _hidden[i] = v;
                break;
        }
    }

    private void ClearBox(int i)
    {
        if (_ctrls[i] is ComboBox { IsEditable: false } cb)
            cb.SelectedIndex = -1;
        else
            SetText(i, "");
    }

    private void ResetBox(int i)
    {
        var (text, choose) = _starts[i];
        if (_ctrls[i] is ComboBox { IsEditable: false } cb)
            cb.SelectedIndex = choose > 0 ? choose - 1 : -1;
        else
            SetText(i, text);
    }

    private Control? FirstBox()
    {
        for (int i = 0; i < _fields.Count; i++)
        {
            if (_fields[i].Hidden || _rows[i].Visibility != Visibility.Visible)
                continue;
            // a list with only one choice (;face Result: Rejected) has nothing to pick: skip it
            if (GetText(i) == "" || (_fields[i].HasItems && _fields[i].Items!.Count > 1))
                return _ctrls[i];
        }
        return _ctrls.FirstOrDefault(c => c is not null);
    }

    private bool OnlyOn(int i)
    {
        var f = _fields[i];
        if (f.OnlyBox is null)
            return true;
        for (int j = 0; j < _fields.Count; j++)
            if (j != i && _fields[j].Key.Equals(f.OnlyBox, StringComparison.OrdinalIgnoreCase))
                return GetText(j).Trim().StartsWith(f.OnlyValue!, StringComparison.OrdinalIgnoreCase);
        return true;
    }

    // ---- live updates ----
    private void Changed()
    {
        if (_busy)
            return;
        _busy = true;
        try
        {
            AfterFill();
            AutoFill();
            OnlyShow();
            RecallFill();
            TableNotes();
            ShowPreview();
        }
        finally
        {
            _busy = false;
        }
    }

    /// <summary>"after From": the From time plus the minutes, wrapping past midnight.</summary>
    private void AfterFill()
    {
        for (int i = 0; i < _fields.Count; i++)
        {
            var f = _fields[i];
            if (f.After is null)
                continue;
            var want = "";
            for (int j = 0; j < _fields.Count; j++)
                if (j != i && _fields[j].Key.Equals(f.After, StringComparison.OrdinalIgnoreCase))
                {
                    want = Forms.TimePlus(GetText(j).Trim(), f.AfterMinutes);
                    break;
                }
            _hidden[i] = want;
        }
    }

    /// <summary>"if" options: fill a box while another box starts with the text, unless you typed your own.</summary>
    private void AutoFill()
    {
        for (int i = 0; i < _fields.Count; i++)
        {
            var f = _fields[i];
            if (f.Conditions is null)
                continue;
            var want = Forms.ConditionValue(f, Enumerable.Range(0, _fields.Count).Where(j => j != i).Select(GetText));
            var had = _autoVals.TryGetValue(i, out var h) ? h : "";
            var cur = GetText(i);
            if (cur == "" || cur == had)
            {
                if (cur != want)
                    SetText(i, want);
                _autoVals[i] = want;
            }
        }
    }

    private void OnlyShow()
    {
        for (int i = 0; i < _fields.Count; i++)
        {
            if (_fields[i].OnlyBox is null)
                continue;
            var want = OnlyOn(i) ? Visibility.Visible : Visibility.Collapsed;
            if (_rows[i].Visibility != want)
                _rows[i].Visibility = want;
        }
    }

    private int RecallPartner(int of)
    {
        for (int j = 0; j < _fields.Count; j++)
            if (j != of && _fields[j].Key.Equals(_fields[of].Recall, StringComparison.OrdinalIgnoreCase) && !_multi.ContainsKey(j))
                return j;
        return -1;
    }

    /// <summary>recall boxes: what was typed last time for the table, machine or place in the other box.</summary>
    private void RecallFill()
    {
        if (!_fields.Any(f => f.Recall is not null))
            return;
        var vals = Collect(false);
        for (int i = 0; i < _fields.Count; i++)
        {
            if (_fields[i].Recall is null)
                continue;
            int j = RecallPartner(i);
            if (j < 0)
                continue;
            var had = _recallVals.TryGetValue(i, out var h) ? h : "";
            var cur = GetText(i);
            if (cur != "" && cur != had)
                continue;
            var want = GetText(j).Trim() == "" ? "" : Runner.RecallGet(_fields[i].Key, vals[j]);
            if (cur != want)
                SetText(i, want);
            _recallVals[i] = want;
        }
    }

    /// <summary>A table you logged closed this shift, picked in a fill or card change: a note, not a block.</summary>
    private void TableNotes()
    {
        var closed = _closedTables;
        if (closed.Count == 0)
            return;
        var vals = Collect(false);
        for (int i = 0; i < _fields.Count; i++)
        {
            var f = _fields[i];
            if (f.TableOrder != "openfirst" || _multi.ContainsKey(i))
                continue;
            var note = closed.TryGetValue(vals[i], out var at) ? $"  (you logged {vals[i]} closed at {at})" : "";
            var text = f.Label + note;
            if (_labels[i].Text != text && note != "")
            {
                _labels[i].Inlines.Clear();
                _labels[i].Inlines.Add(new System.Windows.Documents.Run(f.Key));
                _labels[i].Inlines.Add(new System.Windows.Documents.Run(f.Hint + note) { FontWeight = FontWeights.Normal, Foreground = Ui.Brush("Amber") });
            }
        }
    }

    /// <summary>Pick-or-type lists: typing the start of an item fills in the rest, selected.</summary>
    private void Complete(int i)
    {
        if (_busy || _ctrls[i] is not ComboBox cb)
            return;
        var txt = cb.Text ?? "";
        int was = _prevLen.TryGetValue(i, out var p) ? p : 0;
        _prevLen[i] = txt.Length;
        if (txt.Length <= was || txt == "")
            return;
        var hit = Forms.Complete(_fields[i].Items!, txt);
        if (hit is null)
            return;
        _busy = true;
        try
        {
            _prevLen[i] = hit.Length;
            cb.Text = hit;
            if (cb.Template.FindName("PART_EditableTextBox", cb) is TextBox inner)
                inner.Select(txt.Length, hit.Length - txt.Length);
        }
        finally
        {
            _busy = false;
        }
    }

    private void ShowPreview()
    {
        string output;
        if (_multi.Count > 0)
            output = _build(Joined(Collect(false)));
        else
            output = string.Concat(_done.Select(d => d + "\n")) + _build(Collect(false));
        if (_preview.Text != output)
            _preview.Text = output;
    }

    // ---- values ----
    /// <summary>The boxes as they go into the log; save = true keeps the remembered ones for next time.</summary>
    private List<string> Collect(bool save)
    {
        var vals = new List<string>();
        for (int i = 0; i < _fields.Count; i++)
        {
            var f = _fields[i];
            var v = Forms.Value(f, GetText(i), OnlyOn(i));
            if (save)
                Runner.Remember(f, v);
            vals.Add(v);
        }
        if (save)
        {
            for (int i = 0; i < _fields.Count; i++)
            {
                if (_fields[i].Recall is null)
                    continue;
                int j = RecallPartner(i);
                if (j >= 0 && GetText(i).Trim() != "" && GetText(j).Trim() != "")
                    Runner.RecallPut(_fields[i].Key, vals[j], GetText(i).Trim());
            }
        }
        return vals;
    }

    private List<string> Joined(List<string> vals)
    {
        foreach (var (i, list) in _multi)
        {
            var all = list.ToList();
            if (GetText(i).Trim() != "" && !all.Contains(vals[i], StringComparer.OrdinalIgnoreCase))
                all.Add(vals[i]);
            vals[i] = all.Count > 0 ? Forms.JoinList(all) : _fields[i].Placeholder;
        }
        return vals;
    }

    /// <summary>True when nothing was typed: every plain box is empty or as it started.</summary>
    private bool Untouched()
    {
        for (int i = 0; i < _fields.Count; i++)
        {
            if (_fields[i].HasItems || _fields[i].Hidden)
                continue;
            var t = GetText(i);
            if (t.Trim() != "" && t != _starts[i].Text)
                return false;
        }
        return true;
    }

    /// <summary>Roughly what was typed: what's in each box you changed (a pick counts as 1), plus a Tab or Enter per box.</summary>
    private long TypedNow()
    {
        long n = 0;
        for (int i = 0; i < _fields.Count; i++)
        {
            var f = _fields[i];
            if (f.Hidden || _padMarks.Contains(i))
                continue;
            var v = GetText(i).Trim();
            n += 1;
            if (v == "")
            {
                n += f.Placeholder.Length;
                continue;
            }
            if (v == _starts[i].Text || (_autoVals.TryGetValue(i, out var a) && v == a) || (_recallVals.TryGetValue(i, out var r) && v == r))
                continue;
            n += f.HasItems && f.Items!.Contains(v, StringComparer.OrdinalIgnoreCase) ? 1 : v.Length;
        }
        return n;
    }

    private bool QuickReady()
    {
        for (int i = 0; i < _fields.Count; i++)
        {
            if (!OnlyOn(i) || _fields[i].Hidden)
                continue;
            if (GetText(i) == "" || (_fields[i].HasItems && !_padMarks.Contains(i)))
                return false;
        }
        return _fields.Count > 0;
    }

    /// <summary>"auto" (;face): goes in by itself when every shown box has something.</summary>
    private bool AutoReady()
    {
        if (!_fields.Any(f => f.AutoGo) || _restored != "")
            return false;
        for (int i = 0; i < _fields.Count; i++)
        {
            if (!OnlyOn(i) || _fields[i].Hidden)
                continue;
            if (GetText(i).Trim() == "")
                return false;
        }
        return true;
    }

    // ---- call pad ----
    private void MarkFromPad(int i)
    {
        _padMarks.Add(i);
        var f = _fields[i];
        _labels[i].Inlines.Clear();
        _labels[i].Inlines.Add(new System.Windows.Documents.Run(f.Key));
        _labels[i].Inlines.Add(new System.Windows.Documents.Run(f.Hint + "  (from your call pad)") { FontWeight = FontWeights.Normal, Foreground = Ui.Brush("Accent") });
    }

    /// <summary>Puts a value in one box. A list you must pick from only takes an item it has. (PadPut)</summary>
    private bool PadPut(int i, string val)
    {
        var f = _fields[i];
        if (f.IsPickOnly)
        {
            int hit = f.Items!.FindLastIndex(it => it.Equals(val, StringComparison.OrdinalIgnoreCase));
            if (hit < 0)
                return false;
            ((ComboBox)_ctrls[i]!).SelectedIndex = hit;
        }
        else if (f.HasItems)
            SetText(i, val);
        else
        {
            if (GetText(i).Trim() != "")
                return false;
            SetText(i, val);
        }
        return true;
    }

    /// <summary>Fills the boxes the pad has an answer for. For a machine fill or table form: the rows to enter. (PadFill)</summary>
    private (int, List<PadRow>) PadFill(PadHints h)
    {
        int n = 0;
        bool hasBuyIn = _fields.Any(f => f.Key == "Buy-in");
        bool hasWindow = _fields.Any(f => f.Key.StartsWith("window", StringComparison.OrdinalIgnoreCase));
        if (h.Fills.Count > 0 && _fields.Any(f => f.Key.Equals("machine", StringComparison.OrdinalIgnoreCase) && f.HasItems && f.Items!.Contains(h.Fills[0].Machine!, StringComparer.OrdinalIgnoreCase)))
            return (0, h.Fills);
        if (h.Rows.Count > 0 && _fields.Any(f => f.Key.StartsWith("table", StringComparison.OrdinalIgnoreCase)))
            return (0, h.Rows);
        var jack = hasWindow ? h.Jack : null;
        for (int i = 0; i < _fields.Count; i++)
        {
            var f = _fields[i];
            if (f.Hidden || _ctrls[i] is null)
                continue;
            if (f.Kind == "time" && h.Time is not null)
            {
                SetText(i, h.Time);
                MarkFromPad(i);
                n++;
                continue;
            }
            if (f.AlertCopy || f.MatchCopy || f.Kind == "time")
                continue;
            var k = f.Key.ToLowerInvariant();
            string? val = null;
            if (k.Contains("machine"))
                val = jack?.Machine ?? h.Machine;
            else if (k.StartsWith("table"))
                val = h.Table;
            else if ((k == "amount" && !hasBuyIn) || k == "tito value")
                val = jack?.Amount ?? h.Money;
            else if (k.StartsWith("alert #"))
                val = h.Alert;
            else if (k.StartsWith("asset #"))
                val = h.Asset;
            else if (k == "reason")
                val = h.Reason;
            else if (k.StartsWith("account #"))
                val = h.Account;
            else if (k.StartsWith("window") && jack is not null)
                val = jack.Window;
            else if (k == "paid")
                val = h.Paid;
            if (string.IsNullOrEmpty(val))
                continue;
            if (PadPut(i, val))
            {
                MarkFromPad(i);
                n++;
            }
        }
        return (n, new List<PadRow>());
    }

    /// <summary>One shorthand row (machine, table, amount, note) into the boxes. (PadSetRow)</summary>
    private void PadSetRow(PadRow row)
    {
        for (int i = 0; i < _fields.Count; i++)
        {
            var f = _fields[i];
            if (_ctrls[i] is null)
                continue;
            var k = f.Key.ToLowerInvariant();
            string? val = null;
            if (k == "machine") val = row.Machine;
            else if (k.StartsWith("table")) val = row.Table;
            else if (k == "amount") val = row.Amount;
            else if (k == "note") val = row.Note;
            if (string.IsNullOrEmpty(val))
                continue;
            if (f.HasItems)
            {
                if (PadPut(i, val))
                    MarkFromPad(i);
            }
            else
            {
                SetText(i, val);
                MarkFromPad(i);
            }
        }
    }

    /// <summary>A box that already has what it needs, so a shorthand word is not for it. (PadSkipBox)</summary>
    private bool PadSkip(int i)
    {
        var f = _fields[i];
        if (f.OnlyBox is not null && _rows[i].Visibility != Visibility.Visible)
            return true;
        if (f.Hidden || f.Recall is not null || _ctrls[i] is null)
            return true;
        if (f.HasItems)
            return f.Items!.Count == 1 || f.NextStep || f.SavedValue is not null || (f.FromCopy && f.Choose is > 0);
        if (f.Kind == "time" && !string.IsNullOrEmpty(f.Default))
            return true;
        return GetText(i).Trim() != "";
    }

    /// <summary>The words after a code word on the pad fill the boxes in order; the last plain box takes the rest. (PadWords)</summary>
    private (int N, bool Complete) PadWords(List<string> words)
    {
        int n = 0, wi = 0;
        int lastPlain = -1;
        for (int i = 0; i < _fields.Count; i++)
            if (!_padMarks.Contains(i) && !PadSkip(i) && !_fields[i].HasItems && _fields[i].Kind == "")
                lastPlain = i;
        for (int i = 0; i < _fields.Count && wi < words.Count; i++)
        {
            if (_padMarks.Contains(i) || PadSkip(i))
                continue;
            var f = _fields[i];
            var w = words[wi];
            string val;
            if (f.HasItems)
            {
                int hit = CallPad.MatchItem(f.Items!, w);
                if (hit > 0)
                    val = f.Items![hit - 1];
                else if (f.IsPickOnly)
                    break;
                else
                    val = w;
            }
            else if (f.Kind == "money")
            {
                val = CallPad.PadAmount(w);
                if (val == "")
                    break;
            }
            else if (f.Kind == "time")
            {
                if (!System.Text.RegularExpressions.Regex.IsMatch(w, @"^(\d{3,4}|\d{1,2}:\d\d)$"))
                    break;
                val = w;
            }
            else if (f.Kind == "percent")
            {
                if (!System.Text.RegularExpressions.Regex.IsMatch(w, @"^\d{1,3}(\.\d+)?%?$"))
                    break;
                val = w.TrimEnd('%');
            }
            else if (i == lastPlain)
            {
                val = string.Join(" ", words.Skip(wi));
                wi = words.Count - 1;
            }
            else
                val = w;
            if (!PadPut(i, val))
                break;
            MarkFromPad(i);
            n++;
            wi++;
        }
        bool complete = wi >= words.Count;
        if (complete)
            for (int i = 0; i < _fields.Count; i++)
                if (!_padMarks.Contains(i) && !PadSkip(i))
                {
                    complete = false;
                    break;
                }
        return (n, complete);
    }

    /// <summary>After the form shows: one set of boxes per fill row, the open/closed tables, the words for the boxes.</summary>
    private void PadAfterShow()
    {
        if (_hints is null)
            return;
        if (_padRows.Count > 0)
        {
            for (int r = 0; r < _padRows.Count; r++)
            {
                PadSetRow(_padRows[r]);
                if (r < _padRows.Count - 1)
                    AddAnother();
            }
            _padUsed = _padRows.Count;
            Changed();
        }
        if (_hints.Opened is not null)
        {
            foreach (var (i, list) in _multi)
            {
                var k = _fields[i].Key.ToLowerInvariant();
                var src = k == "opened" ? _hints.Opened : k == "closed" ? _hints.Closed : null;
                if (src is null)
                    continue;
                list.AddRange(src);
                _padUsed += src.Count;
            }
            Changed();
        }
        if (_hints.Generic && _hints.Words is { Count: > 0 } words)
        {
            var (n, complete) = PadWords(words);
            _padUsed += n;
            if (complete)
            {
                _hints.Go = true;
                _hints.Expect = 0;
            }
            Changed();
        }
    }

    // ---- keys and buttons ----
    private void OnKey(object sender, KeyEventArgs e)
    {
        bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
        switch (e.Key)
        {
            case Key.Enter:
                e.Handled = true;
                if (ctrl)
                    AddAnother();
                else
                    Submit();
                break;
            case Key.Escape:
                e.Handled = true;
                Cancel();
                break;
            case Key.Tab:
                e.Handled = true;
                Move(shift ? -1 : 1);
                break;
        }
    }

    private void Move(int dir)
    {
        var boxes = Enumerable.Range(0, _fields.Count).Where(i => _ctrls[i] is not null && _rows[i].Visibility == Visibility.Visible).ToList();
        if (boxes.Count == 0)
            return;
        int cur = boxes.FindIndex(i => _ctrls[i]!.IsKeyboardFocusWithin);
        int next = cur < 0 ? 0 : ((cur + dir) % boxes.Count + boxes.Count) % boxes.Count;
        var c = _ctrls[boxes[next]]!;
        c.Focus();
        if (c is TextBox tb)
            tb.SelectAll();
    }

    private void KeepCancelled()
    {
        if (Untouched())
            return;
        var vals = Enumerable.Range(0, _fields.Count).Select(GetText).ToList();
        if (string.Join("\u0001", vals) != _restored)
            Runner.Cancelled = (_title, vals, Environment.TickCount64);
    }

    private void Cancel()
    {
        Close();
    }

    private void AddAnother()
    {
        if (_multi.Count > 0)
        {
            var vals = Collect(false);
            int most = 0;
            int? first = null;
            foreach (var (i, list) in _multi)
            {
                first ??= i;
                var v = GetText(i).Trim();
                if (v != "")
                {
                    _typed += v.Length + 1;
                    if (!list.Contains(vals[i], StringComparer.OrdinalIgnoreCase))
                        list.Add(vals[i]);
                    ClearBox(i);
                }
                most = Math.Max(most, list.Count);
            }
            Changed();
            if (most > 0)
                Title = _title + "  (" + most + " added)";
            if (first is { } fi)
                _ctrls[fi]?.Focus();
            return;
        }
        if (Untouched())
        {
            FirstBox()?.Focus();
            return;
        }
        RecallFill();
        _typed += TypedNow();
        _done.Add(_build(Collect(true)));
        for (int i = 0; i < _fields.Count; i++)
            ResetBox(i);
        _autoVals.Clear();
        _recallVals.Clear();
        Changed();
        Title = _title + "  (" + _done.Count + " added)";
        FirstBox()?.Focus();
    }

    private void Submit()
    {
        if (_finished)
            return;
        string output;
        RecallFill();
        if (_multi.Count > 0)
        {
            _typed += TypedNow();
            output = _build(Joined(Collect(true)));
        }
        else
        {
            if (!(_done.Count > 0 && Untouched()))
            {
                _typed += TypedNow();
                _done.Add(_build(Collect(true)));
            }
            output = string.Join("\n", _done);
        }
        _finished = true;
        Close();
        if (_padUsed > 0)
            _typed += PadState.Current.Keys + 2;
        Runner.Finish(_set, output, _title, _trigLen, _typed, _fill, _target, _startedAt, _padUsed > 0 ? PadState.CallUsed : null);
    }
}
