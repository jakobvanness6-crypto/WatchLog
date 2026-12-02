using System.Text;
using Watchlog.Core;

public class TemplateDocumentTests
{
    private const string Sample =
        "# Wording version: Nov 28, 2026 (5)\r\n" +
        "@tables = UT201 | FB202\r\n" +
        "\r\n" +
        "# ----- FORMS ------\r\n" +
        "\r\n" +
        ";jack (Jackpot) = Paid {Amount: money} at {Machine}. >> %slots% | Jackpot | {Reference: recall Machine | blank=}\r\n" +
        ";face (Facial recognition) = Alert #{Alert #: alertcopy | auto}\\n{Result: Rejected} {repeat}\\n >> Security Desk | Facial | NA | end | new\r\n" +
        "\r\n" +
        "# ----- QUICK TEMPLATES (short ones) -----\r\n" +
        ";selfex (Self-exclusion) = Security Supervisor advised. >> Security Office | Self-Exclusion |\r\n" +
        ";interior = Security performed interior door check\r\n" +
        "\r\n" +
        "+Break = Surveillance | Duty | NA | Break\r\n" +
        "+Start = Surveillance | Duty | NA | Start of Shift | end\r\n";

    [Fact]
    public void Reads_templates_lists_full_logs_and_sections()
    {
        var doc = TemplateDocument.FromText(Sample);
        Assert.Equal(4, doc.Templates.Count);
        Assert.Single(doc.Lists);
        Assert.Equal(2, doc.FullLogs.Count);
        Assert.Equal(new[] { "Forms", "Quick templates" }, doc.Sections.Select(s => s.Name));
        var jack = doc.Templates[0];
        Assert.Equal(";jack", jack.Trigger);
        Assert.Equal("Jackpot", jack.Name);
        Assert.Equal("Paid {Amount: money} at {Machine}.", jack.Wording);
        Assert.True(jack.FillsDailyLog);
        Assert.Equal("%slots%", jack.Location);
        Assert.Equal("{Reference: recall Machine | blank=}", jack.Reference);
        Assert.Equal("Forms", jack.Section);
        var face = doc.Templates[1];
        Assert.True(face.Repeat);
        Assert.True(face.ClickEnd);
        Assert.True(face.AlwaysNew);
        Assert.Contains("\n", face.Wording);
    }

    [Fact]
    public void Unchanged_lines_round_trip_exactly()
    {
        var doc = TemplateDocument.FromText(Sample);
        foreach (var t in doc.Templates.Where(t => t.Trigger != ";face"))
            Assert.Equal(doc.Lines[t.Line].Trim(), t.ToLine());
        foreach (var l in doc.Lists)
            Assert.Equal(doc.Lines[l.Line].Trim(), l.ToLine());
        foreach (var f in doc.FullLogs)
            Assert.Equal(doc.Lines[f.Line].Trim(), f.ToLine());
        // {repeat} moves to the end, the same as Watchlog's editor does it
        var face = doc.Templates.Single(t => t.Trigger == ";face");
        Assert.Equal(";face (Facial recognition) = Alert #{Alert #: alertcopy | auto}\\n{Result: Rejected}\\n >> Security Desk | Facial | NA | end | new {repeat}", face.ToLine());
    }

    [Fact]
    public void Editing_one_template_changes_only_its_line()
    {
        var doc = TemplateDocument.FromText(Sample);
        var before = doc.Lines.ToList();
        var t = doc.Templates.Single(x => x.Trigger == ";interior").Copy();
        t.Wording = "Security performed interior door check on {Door}";
        doc.Save(t);
        var changed = Enumerable.Range(0, before.Count).Where(i => before[i] != doc.Lines[i]).ToList();
        Assert.Single(changed);
        Assert.Equal(";interior = Security performed interior door check on {Door}", doc.Lines[changed[0]]);
        Assert.Contains("\r\n", doc.Text);
    }

    [Fact]
    public void New_template_goes_at_the_end_of_its_section()
    {
        var doc = TemplateDocument.FromText(Sample);
        doc.Save(new EditableTemplate { Line = -1, Trigger = ";found", Name = "Found item", Wording = "Found {Item}", Section = "Forms" });
        var found = doc.Templates.Single(x => x.Trigger == ";found");
        Assert.Equal("Forms", found.Section);
        Assert.Equal(doc.Templates.Single(x => x.Trigger == ";face").Line + 1, found.Line);
    }

    [Fact]
    public void Daily_log_options_and_delete()
    {
        var doc = TemplateDocument.FromText(Sample);
        var t = doc.Templates.Single(x => x.Trigger == ";interior").Copy();
        t.FillsDailyLog = true;
        t.Location = "Back of House";
        t.Topic = "Call - Radio";
        t.Reference = "NA";
        t.AlwaysNew = true;
        t.ClickEnd = true;
        Assert.Equal(";interior = Security performed interior door check >> Back of House | Call - Radio | NA | end | new", t.ToLine());
        doc.Save(t);
        int n = doc.Templates.Count;
        doc.DeleteLine(doc.Templates.Single(x => x.Trigger == ";interior").Line);
        Assert.Equal(n - 1, doc.Templates.Count);
    }

    [Fact]
    public void Checks_like_watchlog()
    {
        var doc = TemplateDocument.FromText(Sample);
        var t = new EditableTemplate { Line = -1, Trigger = ";ja", Wording = "x {Table: @nope} {", Section = "Forms" };
        var p = doc.Problems(t, new[] { ";other" }, new[] { ";prd" }, Array.Empty<string>());
        Assert.Contains(p, x => x.Contains("start the same way"));
        Assert.Contains(p, x => x.Contains("no matching }"));
        Assert.Contains(p, x => x.Contains("@nope"));
        Assert.Contains(doc.Problems(new EditableTemplate { Line = -1, Trigger = "jack2", Wording = "x" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>()), x => x.Contains("Start the shortcut with ;"));
        Assert.Contains(doc.Problems(new EditableTemplate { Line = -1, Trigger = ";time", Wording = "x" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>()), x => x.Contains("stamp"));
        Assert.Contains(doc.Problems(new EditableTemplate { Line = -1, Trigger = ";prd2", Wording = "x" }, Array.Empty<string>(), new[] { ";prd" }, Array.Empty<string>()), x => x.Contains("login"));
        Assert.Empty(doc.Problems(new EditableTemplate { Line = -1, Trigger = ";found", Wording = "Found {Table: @tables}" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>()));
        var own = doc.Templates.Single(x => x.Trigger == ";jack");
        Assert.Empty(doc.Problems(own, Array.Empty<string>(), Array.Empty<string>(), new[] { "slots" }));
    }

    [Fact]
    public void Wording_version_is_bumped()
    {
        var doc = TemplateDocument.FromText(Sample);
        Assert.Equal("Nov 28, 2026 (6)", doc.BumpVersion(new DateTime(2026, 11, 28, 10, 0, 0)));
        Assert.Equal("Nov 29, 2026 (1)", doc.BumpVersion(new DateTime(2026, 11, 29, 10, 0, 0)));
    }

    [Fact]
    public void Write_backs_up_keeps_bom_and_line_ends()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var file = Path.Combine(dir, "templates.txt");
            File.WriteAllText(file, Sample, new UTF8Encoding(true));
            var doc = TemplateDocument.Open(file);
            Assert.True(doc.Bom);
            Assert.True(doc.Crlf);
            Assert.False(doc.ChangedOnDisk());
            var t = doc.Templates.Single(x => x.Trigger == ";interior").Copy();
            t.Name = "Interior door check";
            doc.Save(t);
            var backup = doc.Write(Path.Combine(dir, "template backups"), new DateTime(2026, 11, 29, 9, 30, 0));
            Assert.True(File.Exists(backup));
            Assert.Equal(Sample, File.ReadAllText(backup));
            var bytes = File.ReadAllBytes(file);
            Assert.Equal(0xEF, bytes[0]);
            var text = File.ReadAllText(file);
            Assert.Contains(";interior (Interior door check) = Security performed interior door check\r\n", text);
            Assert.Contains("# Wording version: Nov 29, 2026 (1)", text);
            Assert.False(File.Exists(file + ".saving"));
            Assert.False(doc.ChangedOnDisk());
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Real_templates_file_round_trips()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", "templates.txt");
        if (!File.Exists(path))
            return;
        var doc = TemplateDocument.Open(path);
        Assert.True(doc.Templates.Count >= 30);
        foreach (var t in doc.Templates)
        {
            var original = doc.Lines[t.Line].Trim();
            // lines with {repeat} in the middle are rewritten with it at the end (same meaning)
            if (original.Contains("{repeat}") && !original.EndsWith("{repeat}"))
                continue;
            Assert.Equal(original, t.ToLine());
        }
        foreach (var l in doc.Lists)
            Assert.Equal(doc.Lines[l.Line].Trim(), l.ToLine());
        foreach (var f in doc.FullLogs)
            Assert.Equal(doc.Lines[f.Line].Trim(), f.ToLine());
        foreach (var t in doc.Templates)
            Assert.Empty(doc.Problems(t, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>()));
    }
}
