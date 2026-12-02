using Watchlog.Core;

public class JournalTests
{
    private const string Sample =
        "=== Shift started Sat Nov 28, 2026  18:02  (BAY1-PC) ===\n\n" +
        "18:05  Jackpot  [k112]\n" +
        "       Jackpot paid at machine 1234\n" +
        "       Amount $12,000\n\n" +
        "18:40  Alert Grid clear\n\n" +
        "=== Shift ended 05:58 ===\n\n" +
        "\n=== Shift started Sun Nov 29, 2026  06:01  (BAY2-PC) ===\n\n" +
        "06:10  Break  [k40]\n" +
        "       Break 06:10 to 06:25\n\n";

    [Fact]
    public void Reads_shifts_entries_and_keystrokes()
    {
        var shifts = Journal.Parse(Sample, "2026-11-28.txt");
        Assert.Equal(2, shifts.Count);

        var first = shifts[0];
        Assert.Equal("Sat Nov 28, 2026  18:02", first.Started);
        Assert.Equal("BAY1-PC", first.Pc);
        Assert.True(first.Ended);
        Assert.Equal("05:58", first.EndedAt);
        Assert.Equal(2, first.Entries.Count);
        Assert.Equal("Jackpot", first.Entries[0].Title);
        Assert.Equal(112, first.Entries[0].Keys);
        Assert.Equal("Jackpot paid at machine 1234\nAmount $12,000", first.Entries[0].Body);
        Assert.Null(first.Entries[1].Keys);

        Assert.False(shifts[1].Ended);
        Assert.Equal("Break", shifts[1].Entries[0].Title);
    }

    [Fact]
    public void Counts_only_file_has_titles_without_text()
    {
        var shifts = Journal.Parse("=== Shift started Sat Nov 28, 2026  18:02  (PC) ===\n\n18:05  Jackpot  [k112]\n18:06  Medical\n", "x.txt");
        Assert.Equal(2, shifts[0].Entries.Count);
        Assert.Equal("", shifts[0].Entries[1].Body);
    }

    [Fact]
    public void Hand_edited_lines_are_kept()
    {
        var shifts = Journal.Parse("a note typed by hand\n18:05  Jackpot\n", "2026-11-28.txt");
        Assert.Single(shifts);
        Assert.Equal("a note typed by hand", shifts[0].Entries[0].Title);
        Assert.Equal("2026-11-28", shifts[0].Started);
    }

    [Fact]
    public void Finds_day_files_newest_first_and_ignores_others()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            File.WriteAllText(Path.Combine(dir, "2026-11-27.txt"), "x");
            File.WriteAllText(Path.Combine(dir, "2026-11-28.txt"), "x");
            File.WriteAllText(Path.Combine(dir, "notes.txt"), "x");
            var files = Journal.FindFiles(new[] { dir, Path.Combine(dir, "missing") });
            Assert.Equal(new[] { "2026-11-28", "2026-11-27" }, files.Select(Path.GetFileNameWithoutExtension).ToArray());
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
}
