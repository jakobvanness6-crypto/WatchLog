using Watchlog.Core;

public class TimeSavedTests
{
    private const string Sample = """
        [Info]
        First=2026-11-20
        [Days]
        2026-11-20=10,2,5,1000,0
        2026-11-27=20,4,6,3000,50,3
        2026-11-28=5,1,1,800,20,1
        [Shift]
        Start=20261128180000
        Last=20261128213000
        Ended=0
        Counts=5,1,1,800,20,1
        [ShiftItems]
        Jackpot=3,450,0
        Alert Grid clear=2,0,10
        Login prd=1,20,0
        [ShiftTimes]
        Jackpot=3,30000,15000
        [DayItems]
        2026-11-27|Jackpot=4,600,0
        2026-11-28|Jackpot=3,450,0
        2026-11-28|Alert Grid clear=2,0,10
        """;

    private static TimeSavedData Data() => TimeSavedData.FromIni(IniFile.Parse(Sample));

    [Fact]
    public void Old_lines_with_fewer_numbers_count_the_rest_as_zero()
    {
        var c = Counts.Parse("10,2,5,1000");
        Assert.Equal(new Counts(10, 2, 5, 1000, 0, 0), c);
        Assert.Equal(default, Counts.Parse(""));
        Assert.Equal(default, Counts.Parse(null));
    }

    [Fact]
    public void Adds_up_days()
    {
        var d = Data();
        Assert.Equal(35, d.Total().Logs);
        Assert.Equal(4800, d.Total().Keys);
        Assert.Equal(25, d.Total(new DateOnly(2026, 11, 27)).Logs);
        Assert.Equal(20, d.Total(new DateOnly(2026, 11, 27), new DateOnly(2026, 11, 27)).Logs);
        Assert.Equal(new DateOnly(2026, 11, 20), d.First);
    }

    [Fact]
    public void Shift_is_going_for_six_hours_after_the_last_count()
    {
        var d = Data();
        Assert.True(d.ShiftActive(new DateTime(2026, 11, 28, 23, 0, 0)));
        Assert.Equal(5, d.CurrentShift(new DateTime(2026, 11, 28, 23, 0, 0)).Logs);
        Assert.False(d.ShiftActive(new DateTime(2026, 11, 29, 3, 30, 0)));
        Assert.Equal(0, d.CurrentShift(new DateTime(2026, 11, 29, 3, 30, 0)).Logs);
        Assert.Empty(d.CurrentShiftItems(new DateTime(2026, 11, 29, 4, 0, 0)));
    }

    [Fact]
    public void Ended_shift_is_not_going()
    {
        var d = TimeSavedData.FromIni(IniFile.Parse(Sample.Replace("Ended=0", "Ended=1")));
        Assert.False(d.ShiftActive(new DateTime(2026, 11, 28, 21, 31, 0)));
    }

    [Fact]
    public void Shift_items_most_done_first_with_kinds()
    {
        var items = Data().CurrentShiftItems(new DateTime(2026, 11, 28, 22, 0, 0));
        Assert.Equal("Jackpot", items[0].Name);
        Assert.Equal(ItemKind.Log, items[0].Kind);
        Assert.Equal(ItemKind.Alert, items.Single(i => i.Name == "Alert Grid clear").Kind);
        Assert.Equal(ItemKind.Other, items.Single(i => i.Name == "Login prd").Kind);
    }

    [Fact]
    public void Items_between_days_are_added_by_name()
    {
        var items = Data().ItemsBetween(new DateOnly(2026, 11, 22), new DateOnly(2026, 11, 28));
        var jack = items.Single(i => i.Name == "Jackpot");
        Assert.Equal(7, jack.Times);
        Assert.Equal(1050, jack.Keys);
    }

    [Fact]
    public void Log_timing_average()
    {
        Assert.Equal(10.0, Data().ShiftTimes["Jackpot"].AverageSeconds, 3);
    }

    [Theory]
    [InlineData(0.4, "under a minute")]
    [InlineData(1.0, "about 1 minute")]
    [InlineData(12.4, "about 12 minutes")]
    [InlineData(59.4, "about 59 minutes")]
    [InlineData(210, "about 3.5 hours")]
    public void Describes_time_like_watchlog(double minutes, string expected)
    {
        Assert.Equal(expected, TimeMath.Describe(minutes));
    }

    [Fact]
    public void Keystrokes_at_200_a_minute_and_clicks_at_the_setting()
    {
        Assert.Equal(5.0, TimeMath.Minutes(1000, 0, 0.5), 6);
        Assert.Equal(1.0, TimeMath.Minutes(0, 120, 0.5), 6);
    }

    [Fact]
    public void Seconds_per_click_own_settings_then_team_then_half_a_second()
    {
        var own = IniFile.Parse("[TimeSaved]\nSecondsPerClick=1.2");
        var team = IniFile.Parse("[TimeSaved]\nSecondsPerClick=0.8");
        var none = IniFile.Parse("");
        Assert.Equal(1.2, TimeMath.SecondsPerClick(own, team));
        Assert.Equal(0.8, TimeMath.SecondsPerClick(none, team));
        Assert.Equal(0.5, TimeMath.SecondsPerClick(none, none));
        Assert.Equal(0.5, TimeMath.SecondsPerClick(IniFile.Parse("[TimeSaved]\nSecondsPerClick=99"), none));
    }

    [Fact]
    public void Commas()
    {
        Assert.Equal("1,234,567", TimeMath.Commas(1234567));
    }
}
