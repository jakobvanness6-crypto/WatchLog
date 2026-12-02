using Watchlog.Core;

public class PickerTests
{
    private const string Sample = """
        ;jack (Jackpot) = Operations Supervisor advised of a ${Amount: money} Supervisor Jackpot. >> %slots% | Jackpot | NA
        ;cards (Card change) = Card change on {Table: @tables}. >> %pit% | Card Change | NA
        ;destroy (Card destruction) = Security Officers entered Card Destruction Room.
        ;medical (Medical) = Security Supervisor notified Surveillance of a medical.
        +Break = Surveillance | Duty | NA | Break
        +Card Destruction = Card Destruction Room | Card Destruction | M6 | Security Officers entered Card Destruction Room for Card Destruction.
        """;

    private static List<PickItem> All()
    {
        var set = new TemplateSet();
        TemplateParser.Read(Sample, "templates.txt", set);
        return Picker.AllItems(set);
    }

    private static readonly Dictionary<string, int> NoUses = new();

    [Fact]
    public void Empty_box_pins_then_recent_then_full_logs_then_code_words()
    {
        var rows = Picker.Find("", All(), new[] { "t:;medical" }, new[] { "t:;cards", "t:;medical" }, NoUses);
        Assert.Equal(new[] { "t:;medical", "t:;cards", "e:break", "e:card destruction", "t:;jack", "t:;destroy" }, rows.Select(r => r.Key));
        Assert.Equal("pin", rows[0].Tag);
        Assert.True(rows[0].Pinned);
        Assert.Equal("recent", rows[1].Tag);
    }

    [Fact]
    public void Shortcut_beats_first_letters_beats_name_beats_wording()
    {
        var rows = Picker.Find("jack", All(), Array.Empty<string>(), Array.Empty<string>(), NoUses);
        Assert.Equal("t:;jack", rows[0].Key);
        var cd = Picker.Find("cd", All(), Array.Empty<string>(), Array.Empty<string>(), NoUses);
        // first letters: Card Destruction (full log first on a tie), then Card destruction (;destroy)
        Assert.Equal("e:card destruction", cd[0].Key);
        Assert.Equal("t:;destroy", cd[1].Key);
        Assert.Empty(Picker.Find("zzz", All(), Array.Empty<string>(), Array.Empty<string>(), NoUses));
    }

    [Fact]
    public void Every_word_must_match_and_most_used_get_a_boost()
    {
        var rows = Picker.Find("card", All(), Array.Empty<string>(), Array.Empty<string>(), NoUses);
        Assert.Contains(rows, r => r.Key == "t:;cards");
        var boosted = Picker.Find("card", All(), Array.Empty<string>(), Array.Empty<string>(), new Dictionary<string, int> { ["t:;destroy"] = 30 });
        Assert.True(boosted.FindIndex(r => r.Key == "t:;destroy") < rows.FindIndex(r => r.Key == "t:;destroy") || boosted[0].Key == "t:;destroy");
    }

    [Fact]
    public void Pins_file_round_trip_and_recent()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var f = Path.Combine(dir, "picker pins.txt");
            Assert.True(Picker.SavePins(f, new[] { "t:;jack", "e:break" }));
            Assert.Equal(new[] { "t:;jack", "e:break" }, Picker.ReadPins(f));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
        var ini = IniFile.Parse("[Recent]\nList=t:;jack|e:break|t:;jack\n[Uses]\nt:;jack=12\n");
        Assert.Equal(new[] { "t:;jack", "e:break" }, Picker.ReadRecent(ini));
        Assert.Equal(12, Picker.ReadUses(ini)["t:;jack"]);
    }

    [Fact]
    public void Prefix_setting_changes_what_is_typed()
    {
        Assert.Equal(";jack", Picker.Typed(";jack", ";"));
        Assert.Equal(",jack", Picker.Typed(";jack", ","));
        Assert.Equal(";jack", Picker.Typed(";jack", ""));
    }
}
