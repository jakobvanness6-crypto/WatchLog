using Watchlog.Core;

public class CallPadTests
{
    private static readonly string[] Tables = { "UT201", "FB202", "BJ205", "BJ206", "RO204" };
    private static readonly Dictionary<string, IReadOnlyList<string>> Lists = new()
    {
        ["tables"] = Tables,
        ["alias"] = new[] { "cc=cards", "med=medical" },
    };
    private static readonly string[] Triggers = { ";fill", ";open", ";auto", ";oc", ";jack", ";bv", ";account", ";mfill", ";cards", ";medical" };

    [Fact]
    public void Hints_take_one_of_each_kind()
    {
        var h = CallPad.Hints("guest at b1410 won $4,000, alert 12345678", Tables);
        Assert.Equal("B1410", h.Machine);
        Assert.Equal("4000", h.Money);
        Assert.Equal("12345678", h.Alert);
        Assert.Null(CallPad.Hints("b1410 and c2102", Tables).Machine);
        Assert.Equal("BJ205", CallPad.Hints("issue on bj205", Tables).Table);
        Assert.Equal("5500", CallPad.Hints("about 5.5k", Tables).Money);
    }

    [Fact]
    public void Machine_fills_split_per_machine()
    {
        var (fills, _) = CallPad.Parse("n1 100000 n2 50000 bvs a1 20k");
        Assert.Equal(3, fills.Count);
        Assert.Equal(new PadRow("NRT1", null, "100000", ""), fills[0]);
        Assert.Equal("BVs", fills[1].Note);
        Assert.Equal("ATM1", fills[2].Machine);
        Assert.Equal("20000", fills[2].Amount);
    }

    [Fact]
    public void Shortcuts()
    {
        var fill = CallPad.Shortcut("fill 205 5.5 202 500", Triggers, Lists)!;
        Assert.Equal(";fill", fill.Trigger);
        Assert.True(fill.Hints!.Go);
        Assert.Equal(new PadRow(null, "BJ205", "5500"), fill.Hints.Rows[0]);
        Assert.Equal("500", fill.Hints.Rows[1].Amount);

        var oc = CallPad.Shortcut("open 202 closing 204", Triggers, Lists)!;
        Assert.Equal(";oc", oc.Trigger);
        Assert.Equal(new[] { "FB202" }, oc.Hints!.Opened);
        Assert.Equal(new[] { "RO204" }, oc.Hints.Closed);

        var auto = CallPad.Shortcut("205 206 auto", Triggers, Lists)!;
        Assert.Equal(";auto", auto.Trigger);
        Assert.Equal(2, auto.Hints!.Rows.Count);

        var jack = CallPad.Shortcut("jack c2102 12 w3 cash 2130", Triggers, Lists)!;
        Assert.Equal(new PadJack("C2102", "12000", "3"), jack.Hints!.Jack);
        Assert.Equal("all cash", jack.Hints.Paid);
        Assert.Equal("2130", jack.Hints.Time);
        Assert.Equal(5, jack.Hints.Expect);

        var bv = CallPad.Shortcut("bv c2102 4471 full", Triggers, Lists)!;
        Assert.True(bv.Hints!.Go);
        Assert.Equal("Full", bv.Hints.Reason);

        var cc = CallPad.Shortcut("cc ry301", Triggers, Lists)!;
        Assert.Equal(";cards", cc.Trigger);
        Assert.True(cc.Hints!.Generic);
        Assert.Equal(new[] { "ry301" }, cc.Hints.Words);

        Assert.Null(CallPad.Shortcut("just some notes", Triggers, Lists));
        Assert.Equal(";mfill", CallPad.Shortcut("n3 190800 bvs", Triggers, Lists)!.Trigger);
    }

    [Fact]
    public void Match_items()
    {
        var items = new[] { "Rejected", "Accepted", "Under review" };
        Assert.Equal(1, CallPad.MatchItem(items, "rej"));
        Assert.Equal(3, CallPad.MatchItem(items, "review"));
        Assert.Equal(2, CallPad.MatchItem(items, "2"));
        Assert.Equal(2, CallPad.MatchItem(Tables, "202"));
        Assert.Equal("", CallPad.PadTable("20", Tables));
    }

    [Fact]
    public void Pad_files_round_trip()
    {
        var dir = Path.Combine(Path.GetTempPath(), "wl-pad-" + Guid.NewGuid());
        Directory.CreateDirectory(dir);
        var pad = Path.Combine(dir, "call pad.txt");
        var hist = Path.Combine(dir, "call pad history.txt");
        CallPadFiles.Save(pad, hist, new PadCall { Start = "21:30", Keys = 12, Text = "b1410\nwon 4k" },
            new[] { new PadCall { Start = "20:00", Keys = 3, Text = "old @@@@ call" } });
        var (cur, h, _) = CallPadFiles.Load(pad, hist, DateTime.Now);
        Assert.Equal("21:30", cur.Start);
        Assert.Equal(12, cur.Keys);
        Assert.Equal("b1410\nwon 4k", cur.Text);
        Assert.Single(h);
        Assert.Equal("old @@@ call", h[0].Text);
        Directory.Delete(dir, true);
    }
}
