using System.Text;
using Watchlog.Core;

public class IniFileTests
{
    [Fact]
    public void Reads_sections_and_keys_ignoring_case_and_first_copy_wins()
    {
        var ini = IniFile.Parse("; comment\r\n[Look]\r\nDark=yes\r\ndark=no\r\n\r\n[Days]\r\n2026-11-28=12,3,4,1500,40,2\r\n");
        Assert.Equal("yes", ini.Get("look", "DARK"));
        Assert.Equal("12,3,4,1500,40,2", ini.Get("Days", "2026-11-28"));
        Assert.Equal("fallback", ini.Get("Nope", "x", "fallback"));
    }

    [Fact]
    public void Keys_can_hold_bars_and_values_can_hold_equals()
    {
        var ini = IniFile.Parse("[DayItems]\n2026-11-28|Jackpot=3,450,0\n[X]\na=b=c\n");
        Assert.Equal("3,450,0", ini.Get("DayItems", "2026-11-28|Jackpot"));
        Assert.Equal("b=c", ini.Get("X", "a"));
    }

    [Fact]
    public void Decodes_utf16_utf8_and_ansi()
    {
        const string text = "[A]\nk=café";
        Assert.Equal(text, IniFile.Decode(new byte[] { 0xFF, 0xFE }.Concat(Encoding.Unicode.GetBytes(text)).ToArray()));
        Assert.Equal(text, IniFile.Decode(new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.UTF8.GetBytes(text)).ToArray()));
        Assert.Equal(text, IniFile.Decode(Encoding.UTF8.GetBytes(text)));
        Assert.Equal(text, IniFile.Decode(Encoding.Latin1.GetBytes(text)));
    }

    [Fact]
    public void Missing_file_is_empty()
    {
        var ini = IniFile.Load(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".ini"));
        Assert.False(ini.HasSection("Days"));
    }
}
