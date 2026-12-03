using Watchlog.Core;

public class FormsTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 21, 30, 0);

    private static FormContext Ctx(Dictionary<string, string>? last = null, string copied = "", string bay = "", TablesState? tables = null, Func<string, string>? recent = null) => new()
    {
        Now = Now,
        LastUsed = last is null ? new(StringComparer.OrdinalIgnoreCase) : new(last, StringComparer.OrdinalIgnoreCase),
        Lists = new Dictionary<string, IReadOnlyList<string>>
        {
            ["tables"] = new[] { "UT201", "BJ205", "BJ206", "RO204", "FB202" },
            ["pit"] = new[] { "2=Pit 2", "3=Pit 3" },
            ["slots"] = new[] { "A=Alpha Slots", "C=Charlie Slots" },
        },
        CopiedText = copied,
        PcBay = bay,
        Tables = tables ?? new TablesState(),
        RecentCopy = recent ?? (_ => ""),
    };

    [Fact]
    public void Boxes_once_per_name_with_options()
    {
        var f = Forms.ParseFields("{Machine: caps | blank=AXXXX} at {Time: now} for ${Amount: money | under10k}. {Machine} again", Ctx());
        Assert.Equal(new[] { "Machine", "Time", "Amount" }, f.Select(x => x.Key));
        Assert.True(f[0].Caps);
        Assert.Equal("AXXXX", f[0].Placeholder);
        Assert.Equal("time", f[1].Kind);
        Assert.Equal("21:30", f[1].Default);
        Assert.Equal("money", f[2].Kind);
        Assert.True(f[2].Under10k);
        Assert.Equal("Amount  (e.g. 12 = 12,000)", f[2].Label);
    }

    [Fact]
    public void Now_plus_minutes_and_after()
    {
        var f = Forms.ParseFields("{Time paid: now+10} {From: time} {To: after From} {End: after From +15}", Ctx());
        Assert.Equal("21:40", f[0].Default);
        Assert.Equal("From", f[2].After);
        Assert.Equal(20, f[2].AfterMinutes);
        Assert.Equal(15, f[3].AfterMinutes);
        Assert.True(f[2].Hidden);
        Assert.Equal("00:10", Forms.TimePlus("2350", 20));
        Assert.Equal("21:50", Forms.TimePlus("2130", 20));
        Assert.Equal("", Forms.TimePlus("nope", 20));
    }

    [Fact]
    public void Lists_pick_and_pick_or_type()
    {
        var f = Forms.ParseFields("{Table: @tables | pick} {Paid: all cash | by cheque} {Length: 24 hour | indefinite | if showing signs=24 hour}", Ctx());
        Assert.Equal("list", f[0].Kind);
        Assert.Equal(5, f[0].Items!.Count);
        Assert.Equal("Table", f[0].Label);
        Assert.Equal("Paid  (pick or type)", f[1].Label);
        Assert.Equal(0, f[2].Choose);
        Assert.Equal("24 hour", Forms.ConditionValue(f[2], new[] { "showing signs of intoxication" }));
        Assert.Equal("", Forms.ConditionValue(f[2], new[] { "something else" }));
    }

    [Fact]
    public void Next_opens_on_the_item_after_the_last_one()
    {
        var f = Forms.ParseField("Step: one | two | three | next", Ctx(new() { ["Step"] = "three" }));
        Assert.Equal(1, f.Choose);
        f = Forms.ParseField("Step: one | two | three | next", Ctx(new() { ["Step"] = "one" }));
        Assert.Equal(2, f.Choose);
    }

    [Fact]
    public void Saved_box_from_this_shift_is_not_asked_and_bay_of_this_pc_wins()
    {
        var last = new Dictionary<string, string> { ["Bay"] = "2", ["Bay.at"] = Forms.Stamp(Now.AddHours(-3)) };
        Assert.Equal("2", Forms.ParseField("Bay: saved", Ctx(last)).SavedValue);
        last["Bay.at"] = Forms.Stamp(Now.AddHours(-15));
        Assert.Null(Forms.ParseField("Bay: saved", Ctx(last)).SavedValue);
        Assert.Equal("3", Forms.ParseField("Bay: last", Ctx(last, bay: "3")).SavedValue);
    }

    [Fact]
    public void Alert_copy_fills_without_same_or_lower_check()
    {
        var last = new Dictionary<string, string> { ["Alert #"] = "12345678" };
        var f = Forms.ParseField("Alert #: alertcopy | auto", Ctx(last, recent: k => k == "alert" ? "12345678" : ""));
        Assert.True(f.AutoGo);
        Assert.Equal("12345678", f.Default);
        Assert.Contains("(copied)", f.Label);
        Assert.DoesNotContain("SAME", f.Label);
        f = Forms.ParseField("Alert #: alertcopy", Ctx(last, recent: k => k == "alert" ? "12345600" : ""));
        Assert.Equal("12345600", f.Default);
        Assert.DoesNotContain("LOWER", f.Label);
        var m = Forms.ParseField("Match: matchcopy", Ctx(recent: k => k == "match" ? "67" : ""));
        Assert.Equal("percent", m.Kind);
        Assert.Equal("67", m.Default);
    }

    [Theory]
    [InlineData("12345678", "12345678", "")]
    [InlineData(" #12345678 ", "12345678", "")]
    [InlineData("Alert #12345678", "12345678", "")]
    [InlineData("65%", "", "65")]
    [InlineData("65.4 %", "", "65.4")]
    [InlineData("Match: 71%", "", "71")]
    [InlineData("Alert # 1234567  Match 71%  Rejected", "1234567", "71")]
    [InlineData("1234567", "", "")]
    [InlineData("150%", "", "")]
    [InlineData("Dec 3 2026 20261203 65% 70%", "", "")]
    public void Face_copies_read_alert_and_match(string copy, string alert, string match)
    {
        var (a, m) = Forms.FaceCopies(copy);
        Assert.Equal(alert, a);
        Assert.Equal(match, m);
    }

    [Theory]
    [InlineData("10k", "10,000")]
    [InlineData("1.5K", "1,500")]
    [InlineData("$12.5k", "12,500")]
    [InlineData("10000", "10,000")]
    public void Money_box_reads_k_as_thousands(string typed, string want)
    {
        var f = Forms.ParseField("Amount: money", Ctx());
        Assert.Equal(want, Forms.Value(f, typed));
    }

    [Fact]
    public void Money_k_is_not_multiplied_again_by_under10k()
    {
        var f = Forms.ParseField("Amount: money | under10k", Ctx());
        Assert.Equal("5,000", Forms.Value(f, "5k"));
        Assert.Equal("5,000", Forms.Value(f, "5"));
    }

    [Theory]
    [InlineData("21.30", "21:30")]
    [InlineData("9;45", "9:45")]
    [InlineData("930", "09:30")]
    [InlineData("21:30", "21:30")]
    public void Time_box_reads_dots_and_slips(string typed, string want) => Assert.Equal(want, Forms.FixTime(typed));

    [Fact]
    public void Clip_and_fromcopy()
    {
        Assert.Equal("123456", Forms.ParseField("Emp #: clip", Ctx(copied: "Employee 123456 John")).Default);
        Assert.Equal("", Forms.ParseField("Emp #: clip", Ctx(copied: "1234 and 5678")).Default);
        var f = Forms.ParseField("Title: Supervisor | Security Supervisor | Officer | fromcopy", Ctx(copied: "the Security Supervisor said"));
        Assert.Equal(2, f.Choose);
    }

    [Fact]
    public void Openfirst_puts_open_tables_first_and_offers_all_open()
    {
        var st = new TablesState();
        st.Open.AddRange(new[] { "RO204", "BJ205" });
        var f = Forms.ParseField("Closed: @tables | several | openfirst", Ctx(tables: st));
        Assert.Equal(new[] { "All open (BJ205, RO204)", "BJ205", "RO204", "UT201", "BJ206", "FB202" }, f.Items);
        Assert.Equal("BJ205 and RO204", Forms.Value(f, "All open (BJ205, RO204)"));
    }

    [Fact]
    public void Values_are_fixed_like_watchlog()
    {
        var money = Forms.ParseField("Amount: money | under10k", Ctx());
        Assert.Equal("12,000", Forms.Value(money, "12"));
        Assert.Equal("11,421.11", Forms.Value(money, "11421.11"));
        Assert.Equal("XX,XXX", Forms.Value(money, " "));
        var th = Forms.ParseField("Amount: money | thousands", Ctx());
        Assert.Equal("3,300", Forms.Value(th, "3.3"));
        var time = Forms.ParseField("Time: time", Ctx());
        Assert.Equal("09:30", Forms.Value(time, "930"));
        var pct = Forms.ParseField("Match: percent", Ctx());
        Assert.Equal("67%", Forms.Value(pct, "67"));
        var mach = Forms.ParseField("Machine: caps", Ctx());
        Assert.Equal("NRT3 and B1410", Forms.Value(mach, "n3 and b1410"));
        var table = Forms.ParseField("Table: @tables", Ctx());
        Assert.Equal("FB202", Forms.Value(table, "202"));
        var note = Forms.ParseField("Note: tidy", Ctx());
        Assert.Equal("BVs/Divert", Forms.Value(note, "bvs divert"));
        var emp = Forms.ParseField("Emp: numberprefix=#", Ctx());
        Assert.Equal("#12345", Forms.Value(emp, "12345"));
        Assert.Equal("RN", Forms.Value(emp, "RN"));
        var only = Forms.ParseField("Detail: only Reason=showing signs", Ctx());
        Assert.Equal("XX", Forms.Value(only, "anything", shown: false));
    }

    [Fact]
    public void Fill_template_groups_spaces_and_articles()
    {
        var text = "[{Opened} Opened.][ {Closed} Closed.] Met a/an {Who}. {Extra: blank=} done";
        var fields = Forms.ParseFields(text, Ctx());
        Assert.Equal("BJ205 Closed. Met an employee. done", Forms.FillTemplate(text, fields, new[] { "", "BJ205", "employee", "" }));
        Assert.Equal("Met a guest.", Forms.FixArticles("Met a/an guest."));
    }

    [Fact]
    public void Daily_log_fill_reads_end_new_and_derives_pit_and_slots()
    {
        var out1 = "Jackpot @C2102 paid. >> %slots% | Jackpot | NA | end | new";
        var fill = DailyLogFills.Read(out1)!;
        Assert.True(fill.End);
        Assert.True(fill.New);
        Assert.Equal("Jackpot @C2102 paid.", fill.Synopsis);
        var lists = Ctx().Lists;
        Assert.Equal("Charlie Slots", DailyLogFills.Derive(fill.Location, fill.Synopsis, lists, out var ok));
        Assert.True(ok);
        Assert.Equal("Pit 2", DailyLogFills.Derive("%pit%", "Card change on UT201.", lists, out ok));
        Assert.Null(DailyLogFills.Read("No fill here"));
        Assert.True(DailyLogFills.Read("x >> audit | Pit 2 | 5 | 21:50")!.Audit);
    }

    [Theory]
    [InlineData("TestData/templates-v3.40.4.txt")]
    [InlineData("../../../../../../templates.txt")]
    public void Real_templates_all_parse_into_forms(string file)
    {
        var set = new TemplateSet();
        TemplateParser.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file)), "templates.txt", set);
        var ctx = new FormContext { Now = Now, Lists = Forms.ListMap(set) };
        foreach (var t in set.Templates)
        {
            var text = Forms.RunText(t);
            var fields = Forms.ParseFields(text, ctx);
            var vals = fields.Select(f => Forms.Value(f, f.Default ?? (f.HasItems && f.StartChoice > 0 ? f.Items![f.StartChoice - 1] : ""))).ToList();
            var output = Forms.FillTemplate(text, fields, vals);
            Assert.DoesNotContain("{", output);
            if (t.FillsDailyLog)
                Assert.True(DailyLogFills.Read(output) is not null, t.Trigger + " gave: " + output);
        }
    }

    [Fact]
    public void Time_saved_counts_like_watchlog()
    {
        var ini = new MemoryIniStore();
        TimeSavedWriter.Count(ini, "ts", Now, "log", 120, "Jackpot", 2, 5000);
        TimeSavedWriter.Count(ini, "ts", Now.AddMinutes(5), "log", 30, "Jackpot", 0, 3000);
        Assert.Equal("2,0,0,150,2,0", ini.Read("ts", "Days", "2026-11-29"));
        Assert.Equal("2,0,0,150,2,0", ini.Read("ts", "Shift", "Counts"));
        Assert.Equal("2,150,2", ini.Read("ts", "ShiftItems", "Jackpot"));
        Assert.Equal("2,8000,5000", ini.Read("ts", "ShiftTimes", "Jackpot"));
        Assert.Equal("2,150,2", ini.Read("ts", "DayItems", "2026-11-29|Jackpot"));
        // 7 hours later: a new shift
        TimeSavedWriter.Count(ini, "ts", Now.AddHours(7), "log", 10, "Break");
        Assert.Equal("1,0,0,10,0,0", ini.Read("ts", "Shift", "Counts"));
        Assert.Equal("", ini.Read("ts", "ShiftItems", "Jackpot"));
    }

    [Fact]
    public void Tables_open_and_close()
    {
        var ini = new MemoryIniStore();
        var tables = new[] { "UT201", "BJ205", "RO204" };
        var said = Remembered.NoteTables(ini, "lu", "BJ205 and RO204 Opened.", tables, "Opened", "Closed", Now);
        Assert.Equal("BJ205 open, RO204 open", said);
        Remembered.NoteTables(ini, "lu", "RO204 Closed. >> Pit 2 | Table | NA", tables, "Opened", "Closed", Now);
        var st = Remembered.Tables(ini, "lu", Now);
        Assert.Equal(new[] { "BJ205" }, st.Open);
        Assert.Equal("21:30", st.Closed["RO204"]);
        Assert.Empty(Remembered.Tables(ini, "lu", Now.AddHours(15)).Open);
    }

    [Fact]
    public void Journal_entry_format()
    {
        var e = JournalWriter.Entry(Now, "Jackpot", "Line one\nLine two", 42);
        Assert.Equal("21:30  Jackpot  [k42]\n       Line one\n       Line two\n\n", e);
        var shifts = Journal.Parse("=== Shift started Sun Nov 29, 2026  21:00  (BAY2) ===\n\n" + e, "2026-11-29.txt");
        Assert.Single(shifts);
        Assert.Equal("Jackpot", shifts[0].Entries[0].Title);
    }
}
