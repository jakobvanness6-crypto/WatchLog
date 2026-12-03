using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>
/// Runs code words and full-entry logs in the new app (RunTemplate,
/// TemplateFill and the end of FormPaste in Watchlog): opens the form,
/// pastes the finished log where you were, or fills the iTrak daily log,
/// then counts the time saved and writes the shift journal, into the very
/// same files your Watchlog uses.
/// </summary>
internal static class Runner
{
    private static AppData D => Hands.Data;
    private static IIniStore Ini => WinIniStore.Instance;
    public static string LastUsedFile => Path.Combine(D.Paths.Data, "last used.ini");
    public static string RecallFile => Path.Combine(D.Paths.Home, "remembered.ini");

    /// <summary>A form closed with Esc in the last 10 minutes: what was typed comes back.</summary>
    public static (string Title, List<string> Vals, long At)? Cancelled;

    private static readonly object HandsLock = new();

    /// <summary>Runs work that types or clicks on its own thread, one job at a time, so the windows stay responsive.</summary>
    public static void OnHands(Action work)
    {
        var t = new Thread(() =>
        {
            lock (HandsLock)
            {
                try
                {
                    work();
                }
                catch (Exception ex)
                {
                    Hands.Activity("Error: " + ex.Message);
                    Toast.Box("Something went wrong while typing or clicking:\n\n" + ex.Message, "Watchlog");
                }
            }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.IsBackground = true;
        t.Start();
    }

    public static void Count(string kind, long keys, string name = "", long clicks = 0, long? startedAt = null)
    {
        try
        {
            long? ms = startedAt is { } s ? Environment.TickCount64 - s : null;
            TimeSavedWriter.Count(Ini, D.Paths.TimeSaved, DateTime.Now, kind, keys, name, clicks, ms);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Hands.Activity("Time saved not counted: " + ex.Message);
        }
    }

    public static void WriteJournal(string title, string text, long? keys)
    {
        var mode = D.Cfg("Journal", "Save", "full").Trim().ToLowerInvariant();
        if (mode is not ("full" or "counts" or "off"))
            mode = "full";
        if (mode == "off")
            return;
        var now = DateTime.Now;
        var entry = JournalWriter.Entry(now, title, text, keys, mode);
        if (JournalWriter.Write(D.Paths.JournalFolders[0], entry, now, Environment.MachineName))
            return;
        JournalWriter.Write(D.Paths.JournalFolders[1], entry, now, Environment.MachineName);
    }

    public static string PcBay() => D.Cfg("Bays", Environment.MachineName, "").Trim();

    public static void SetPcBay(string bay)
    {
        bay = bay.Trim();
        if (bay == "" || bay == PcBay())
            return;
        Ini.Write(D.Paths.Settings, "Bays", Environment.MachineName, bay);
        Hands.Activity($"This PC ({Environment.MachineName}) is Bay {bay}");
        Toast.Show($"This PC is now Bay {bay}: Start and End of shift won't ask again.", 6000);
        Hands.Data = AppData.Load();
    }

    public static int AuditMinutes() =>
        int.TryParse(D.Cfg("ITrak", "AuditMinutes", "20").Trim(), out var n) && n > 0 ? n : 20;

    public static IReadOnlyList<string>? Tables(TemplateSet set) => Forms.ListMap(set).TryGetValue("tables", out var t) ? t : null;

    public static FormContext Context(TemplateSet set) => new()
    {
        Now = DateTime.Now,
        LastUsed = Remembered.LastUsed(LastUsedFile, D.Paths.Settings),
        Lists = Forms.ListMap(set),
        CopiedText = Hands.CopiedText(),
        PcBay = PcBay(),
        AuditMinutes = AuditMinutes(),
        RecentCopy = Copies.Recent,
        Tables = Remembered.Tables(Ini, LastUsedFile, DateTime.Now),
    };

    /// <summary>Whether the new app can run this code word itself (the Audit window fill still goes through your Watchlog).</summary>
    public static bool CanRun(Template t) => true;

    /// <summary>[User] NewOperator=yes (own settings.ini; a missing file counts as new).</summary>
    public static bool NewOperator()
    {
        if (!File.Exists(D.Paths.Settings))
            return true;
        return Ini.Read(D.Paths.Settings, "User", "NewOperator", "").Trim().ToLowerInvariant() is "yes" or "1" or "true" or "on";
    }

    /// <summary>Is an extra on when the person hasn't chosen? The team's [Modules] line wins, else on unless a new operator.</summary>
    public static bool ModuleDefault(string name)
    {
        var t = D.TeamSettings.Get("Modules", name, "").Trim().ToLowerInvariant();
        if (t != "")
            return t is not ("no" or "off" or "0" or "false");
        return !NewOperator();
    }

    /// <summary>A code word, picked or typed: its form, or straight in when it has no boxes to ask.</summary>
    public static void RunTemplate(TemplateSet set, Template t, IntPtr target, int trigLen, long startedAt, PadHints? padHints = null, bool fromPad = false)
    {
        Hands.Data = AppData.Load();
        var text = Forms.RunText(t);
        var ctx = Context(set);
        var fields = Forms.ParseFields(text, ctx);
        bool fill = t.FillsDailyLog;
        if (fields.Count == 0)
        {
            Finish(set, Forms.FixArticles(text), t.Title, trigLen, 0, fill, target, startedAt, null);
            return;
        }
        var shown = fields.Where(f => f.SavedValue is null).ToList();
        Func<IReadOnlyList<string>, string> build = vals =>
        {
            var all = new List<string>();
            int j = 0;
            foreach (var f in fields)
                all.Add(f.SavedValue ?? (j < vals.Count ? vals[j++] : f.Placeholder));
            return Forms.FillTemplate(text, fields, all);
        };
        if (shown.Count == 0)
        {
            Finish(set, build(Array.Empty<string>()), t.Title, trigLen, 0, fill, target, startedAt, null);
            return;
        }
        var hints = padHints ?? (fromPad ? null : PadState.HintsNow(Tables(set)));
        // "auto" code words (;face): when every box already has its value (the copied
        // alert # and match %), no form opens at all: straight to iTrak, no window flashing
        if (DirectValues(shown, hints) is { } direct)
        {
            for (int i = 0; i < shown.Count; i++)
                Remember(shown[i], direct[i]);
            if (Cancelled is { } cx && cx.Title == t.Title)
                Cancelled = null;
            Hands.Activity(t.Title + ": every box was already known, logged without a form");
            Finish(set, build(direct), t.Title, trigLen, 0, fill, target, startedAt, null);
            return;
        }
        var form = new FormWindow(set, ctx, t.Title, shown, build, t.Repeat, fill, target, trigLen, startedAt, hints);
        form.Show();
        form.Activate();
    }

    /// <summary>
    /// The boxes' values when an "auto" code word needs nothing from you: every
    /// shown box starts with a value and nothing else could change it (no call
    /// pad words for it, no if / only / recall / after / several boxes). null = open the form.
    /// </summary>
    private static List<string>? DirectValues(List<FormField> shown, PadHints? hints)
    {
        // run from the call pad as "face ...": the form clears the pad when it goes in
        if (!shown.Any(f => f.AutoGo) || hints is { Generic: true })
            return null;
        var vals = new List<string>();
        foreach (var f in shown)
        {
            if (f.Hidden || f.OnlyBox is not null || f.Conditions is not null || f.Recall is not null || f.Several || f.TableOrder is not null)
                return null;
            bool padProof = f.AlertCopy || f.MatchCopy || (f.HasItems && f.Items!.Count == 1);
            if (hints is not null && !padProof)
                return null;
            string start;
            if (f.HasItems)
                start = f.StartChoice > 0 && f.StartChoice <= f.Items!.Count ? f.Items[f.StartChoice - 1] : "";
            else
                start = f.Default ?? "";
            if (start.Trim() == "")
                return null;
            vals.Add(Forms.Value(f, start));
        }
        return vals;
    }

    /// <summary>
    /// A finished log: the tables it opened or closed, then the iTrak daily
    /// log (Enter) or just the wording pasted where you were (Shift+Enter,
    /// or a code word without >>).
    /// </summary>
    public static void Finish(TemplateSet set, string output, string title, int trigLen, long typed, bool fill, IntPtr target, long startedAt, Action? afterPaste)
    {
        var tablesSaid = Remembered.NoteTables(Ini, LastUsedFile, output, Tables(set),
            D.Cfg("Tables", "OpenWord", "Opened").Trim(), D.Cfg("Tables", "CloseWord", "Closed").Trim(), DateTime.Now);
        if (tablesSaid != "")
            Hands.Activity("Open tables: " + tablesSaid);
        bool shiftHeld = Hands.KeyDown(0x10);
        if (fill && !shiftHeld && DailyLogFills.Read(output) is { Audit: true } au)
        {
            string P(int i) => au.Parts.Count > i ? au.Parts[i] : "";
            var wording = au.Synopsis;
            OnHands(() =>
            {
                if (Audit.Fill(title, wording, P(1), P(2), P(3), P(4), startedAt))
                    return;
                // no Audit window or spots: the wording goes where you were
                Count("log", wording.Length - trigLen - typed, title, 0, startedAt);
                Hands.ReturnTo(target);
                Hands.Paste(wording);
                WriteJournal(title, wording, wording.Length - trigLen - typed);
            });
            afterPaste?.Invoke();
            return;
        }
        if (fill && !shiftHeld && DailyLogFills.Read(output) is { Audit: false } dl)
        {
            var lists = Forms.ListMap(set);
            var loc = DailyLogFills.Derive(dl.Location, dl.Synopsis, lists, out var ok1);
            var topic = DailyLogFills.Derive(dl.Topic, dl.Synopsis, lists, out var ok2);
            var reference = DailyLogFills.Derive(dl.Reference, dl.Synopsis, lists, out var ok3);
            if (!ok1 || !ok2 || !ok3)
                Toast.Show("Couldn't tell which pit or slots area: Location left empty.", 3000);
            var job = new EntryJob(title, loc, topic, reference, dl.Synopsis, dl.End, true, !dl.New);
            OnHands(() => ITrak.RunEntry(job, startedAt));
            afterPaste?.Invoke();
            return;
        }
        if (fill)
        {
            output = DailyLogFills.Wording(output);
            Hands.WaitShiftUp();
        }
        long saved = output.Length - trigLen - typed;
        Count("log", saved, title, 0, startedAt);
        OnHands(() =>
        {
            bool back = Hands.ReturnTo(target);
            if (target != IntPtr.Zero && !back)
                Hands.KeepOnClip(output);
            else
                Hands.Paste(output, true);
        });
        WriteJournal(title, output, saved);
        afterPaste?.Invoke();
    }

    /// <summary>A full-entry daily log (Ctrl+Alt+F's list): always a new daily log.</summary>
    public static void RunFullLog(FullLog e, long startedAt)
    {
        Hands.Data = AppData.Load();
        var syn = e.Synopsis;
        if (syn.Contains("{Bay?}"))
        {
            var bay = PcBay();
            if (bay == "")
            {
                var last = Ini.Read(LastUsedFile, "LastUsed", "Bay").Trim();
                var answer = Ask("Which bay is this PC?\n\nKept for this PC, so it is only asked once.", e.Name, last);
                if (string.IsNullOrWhiteSpace(answer))
                    return;
                bay = answer.Trim();
                SetPcBay(bay);
            }
            Ini.Write(LastUsedFile, "LastUsed", "Bay", bay);
            Ini.Write(LastUsedFile, "LastUsed", "Bay.at", Forms.Stamp(DateTime.Now));
            syn = syn.Replace("{Bay?}", bay);
        }
        if (syn.Contains("{Bay}"))
        {
            var bay = SavedBay();
            if (bay == "")
            {
                var answer = Ask("Which bay are you on? (Start of shift keeps it for the rest of the shift.)", e.Name, "");
                if (string.IsNullOrWhiteSpace(answer))
                    return;
                bay = answer.Trim();
                SetPcBay(bay);
                Ini.Write(LastUsedFile, "LastUsed", "Bay", bay);
                Ini.Write(LastUsedFile, "LastUsed", "Bay.at", Forms.Stamp(DateTime.Now));
            }
            syn = syn.Replace("{Bay}", bay);
        }
        var job = new EntryJob(e.Name, e.Location, e.Topic, e.Reference, syn, e.ClickEnd, false, false);
        OnHands(() => ITrak.RunEntry(job, startedAt));
    }

    private static string SavedBay()
    {
        if (PcBay() != "")
            return PcBay();
        var v = Ini.Read(LastUsedFile, "LastUsed", "Bay").Trim();
        var at = Forms.FromStamp(Ini.Read(LastUsedFile, "LastUsed", "Bay.at"));
        return v != "" && at is { } a && Forms.HoursBetween(a, DateTime.Now) < 14 ? v : "";
    }

    /// <summary>Keeps the boxes that remember (last used.ini), this PC's bay, and recall boxes, after a log is made.</summary>
    public static void Remember(FormField f, string value, string partnerValue = "", string recallText = "")
    {
        if (f.Remember && value != f.Placeholder)
        {
            Ini.Write(LastUsedFile, "LastUsed", f.Key, value);
            Ini.Write(LastUsedFile, "LastUsed", f.Key + ".at", Forms.Stamp(DateTime.Now));
            if (f.Key.Equals("Bay", StringComparison.OrdinalIgnoreCase))
                SetPcBay(value);
        }
        if (f.AlertCopy)
            Copies.Forget("alert");
        if (f.MatchCopy)
            Copies.Forget("match");
    }

    public static string TeamRecallFile()
    {
        var shared = D.Cfg("Templates", "Shared", "").Trim(' ', '\t', '"');
        var dir = shared == "" ? "" : Path.GetDirectoryName(shared);
        return string.IsNullOrEmpty(dir) ? "" : Path.Combine(dir, "remembered.ini");
    }

    public static string RecallGet(string box, string partner) =>
        Remembered.RecallGet(Ini, RecallFile, TeamRecallFile(), box, partner);

    public static void RecallPut(string box, string partner, string val)
    {
        if (Remembered.RecallPut(Ini, RecallFile, box, partner, val))
            Hands.Activity("Remembered " + box + " for " + Remembered.RecallKey(partner));
    }

    /// <summary>A small question box with one line to type in. null = cancelled.</summary>
    public static string? Ask(string prompt, string title, string start)
    {
        var w = new Window
        {
            Title = "Watchlog - " + title,
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Topmost = true,
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI"),
        };
        w.SetResourceReference(Window.BackgroundProperty, "Surface");
        var panel = new StackPanel { Margin = new Thickness(20), Width = 360 };
        panel.Children.Add(Ui.Text(prompt, 13.5));
        var box = Ui.Input(start);
        box.Margin = new Thickness(0, 12, 0, 12);
        panel.Children.Add(box);
        string? result = null;
        var ok = Ui.MakeButton("OK", (_, _) => { result = box.Text; w.Close(); }, on: true);
        ok.IsDefault = true;
        ok.HorizontalAlignment = HorizontalAlignment.Right;
        panel.Children.Add(ok);
        w.Content = panel;
        w.Loaded += (_, _) => { box.Focus(); box.SelectAll(); };
        w.KeyDown += (_, e) => { if (e.Key == Key.Escape) w.Close(); };
        w.ShowDialog();
        return result;
    }
}
