using Watchlog.Core;

public class TemplateTests
{
    private const string Sample = """
        # Wording version: Nov 28, 2026 (5)
        # Program version: 3.40.4
        @tables = UT201 | FB202
        @slots = A=Alpha Slots | B=Bravo Slots

        # ----- FORMS ---------------------------------------------------------

        ;jack (Jackpot) = Operations Supervisor advised of a ${Amount: money | under10k} Supervisor Jackpot @{Machine: caps | blank=AXXXX}. Paid {Paid: all cash | by cheque}. >> %slots% | Jackpot | {Reference: recall Machine | blank=}
        ;face (Facial recognition) = Facial Recognition Alert #{Alert #: alertcopy | auto}\n{Result: Rejected} ({Match: matchcopy}) {repeat}\n >> Security Desk - Main Lobby | Facial Recognition Alert Rejected | NA | end | new

        # ----- QUICK TEMPLATES -----------------------------------------------
        ;selfex (Self-exclusion) = Security Supervisor advised taking patron into PlaySmart. >> Security Office | Self-Exclusion |
        ;interior = Security performed interior door check
        ;interior = duplicate
        bad line

        +Break = Surveillance | Duty | NA | Break
        +Start = Surveillance | Duty | NA | Start of Shift Bay {Bay?} Operator | end
        """;

    private static TemplateSet Set()
    {
        var set = new TemplateSet();
        TemplateParser.Read(Sample, "templates.txt", set);
        return set;
    }

    [Fact]
    public void Reads_code_words_with_names_groups_and_daily_log()
    {
        var set = Set();
        var jack = set.Templates.Single(t => t.Trigger == ";jack");
        Assert.Equal("Jackpot", jack.Name);
        Assert.Equal("Forms", jack.Group);
        Assert.True(jack.FillsDailyLog);
        Assert.Equal(new[] { "%slots%", "Jackpot", "{Reference: recall Machine | blank=}" }, jack.DailyLog);
        Assert.Equal(new[] { "Amount", "Machine", "Paid", "Reference" }, jack.Boxes.Select(b => b.Name));
        var paid = jack.Boxes.Single(b => b.Name == "Paid");
        Assert.Equal(new[] { "all cash", "by cheque" }, paid.Choices);
        var amount = jack.Boxes.Single(b => b.Name == "Amount");
        Assert.Empty(amount.Choices);
        Assert.Equal(new[] { "money", "under10k" }, amount.Settings);
    }

    [Fact]
    public void Repeat_and_new_lines()
    {
        var face = Set().Templates.Single(t => t.Trigger == ";face");
        Assert.True(face.Repeat);
        Assert.DoesNotContain("{repeat}", face.Wording);
        Assert.Contains("\n", face.Wording);
        Assert.Equal(5, face.DailyLog.Count);
    }

    [Fact]
    public void Empty_reference_still_fills_the_daily_log()
    {
        var s = Set().Templates.Single(t => t.Trigger == ";selfex");
        Assert.True(s.FillsDailyLog);
        Assert.Equal("", s.DailyLog[2]);
        Assert.False(s.IsForm);
    }

    [Fact]
    public void Plain_template_and_problems()
    {
        var set = Set();
        var interior = set.Templates.Single(t => t.Trigger == ";interior");
        Assert.Equal(";interior", interior.Title);
        Assert.Equal("Quick templates", interior.Group);
        Assert.Contains(set.Problems, p => p.Contains("twice"));
        Assert.Contains(set.Problems, p => p.Contains("missing the = sign"));
    }

    [Fact]
    public void Full_logs_lists_and_versions()
    {
        var set = Set();
        Assert.Equal(2, set.FullLogs.Count);
        Assert.False(set.FullLogs[0].ClickEnd);
        Assert.True(set.FullLogs[1].ClickEnd);
        Assert.Equal("Start of Shift Bay {Bay?} Operator", set.FullLogs[1].Synopsis);
        Assert.Equal(new[] { "UT201", "FB202" }, set.Lists.Single(l => l.Name == "tables").Items);
        Assert.Equal("Nov 28, 2026 (5)", set.WordingVersion);
        Assert.Equal("3.40.4", set.ProgramVersion);
    }

    [Fact]
    public void Split_top_ignores_bars_inside_boxes()
    {
        Assert.Equal(new[] { "A", "{B: x | y}", "C" }, TemplateParser.SplitTop("A | {B: x | y} | C"));
    }

    [Fact]
    public void Reads_the_real_templates_file_if_present()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", "templates.txt");
        if (!File.Exists(path))
            return;
        var set = new TemplateSet();
        TemplateParser.Read(File.ReadAllText(path), "templates.txt", set);
        Assert.True(set.Templates.Count >= 30, "expected the 33 code words");
        Assert.Contains(set.Templates, t => t.Trigger == ";audit");
        Assert.Empty(set.Problems);
    }
}
