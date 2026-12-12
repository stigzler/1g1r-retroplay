using _1g1r_retroplay.Core.GamebaseST.Models;
using _1g1r_retroplay.Core.GamebaseST.Parsing;
using _1g1r_retroplay.Core.GamebaseST.Tags;

namespace _1g1r_retroplay.Core.Tests;

public sealed class GamebaseFileNameParserTests
{
    [Theory]
    [InlineData("Alpha Waves.zip", "Alpha Waves")]
    [InlineData("Alpha Waves (Original).zip", "Alpha Waves")]
    [InlineData("Checkmate (1987)(Diamond)[cr Automation].zip", "Checkmate")]
    [InlineData("Goldrunner (Hit Disks Volume 1)(Pasti Original).zip", "Goldrunner")]
    [InlineData("Pirates! - (Giga Version).zip", "Pirates!")]
    [InlineData("B.A.T..zip", "B.A.T")]
    [InlineData("Sim City v1.0 (1989)(Maxis)[!].zip", "Sim City")]
    public void TryParse_keeps_only_the_title_outside_the_brackets(string fileName, string expectedTitle)
    {
        Assert.True(GamebaseFileNameParser.TryParse(fileName, out GamebaseFileNameParts? parts));

        Assert.NotNull(parts);
        Assert.Equal(expectedTitle, parts.Title);
    }

    [Fact]
    public void TryParse_does_not_strip_punctuation_that_distinguishes_titles()
    {
        Assert.True(GamebaseFileNameParser.TryParse("International Karate +.zip", out GamebaseFileNameParts? plus));
        Assert.True(GamebaseFileNameParser.TryParse("International Karate.zip", out GamebaseFileNameParts? plain));

        Assert.NotEqual(plain!.BaseGroupKey, plus!.BaseGroupKey);
    }

    [Fact]
    public void TryParse_reads_every_bracket_regardless_of_shape()
    {
        // The collection really does contain this malformed shape.
        Assert.True(GamebaseFileNameParser.TryParse(
            "Bard's Tale, The - Tales Of The Unknown (1987)(Electronic Arts)[2 Disks)[!].zip",
            out GamebaseFileNameParts? parts));

        Assert.NotNull(parts);
        Assert.Equal("Bard's Tale, The - Tales Of The Unknown", parts.Title);
        Assert.Equal(1987, parts.Year);
        Assert.Equal(2, parts.FileNameDiskCount);
        Assert.Contains("!", parts.Tags.Select(tag => tag.Text));
    }

    [Theory]
    [InlineData("Sim City v1.0 (1989)(Maxis)[!].zip", "v1.0")]
    [InlineData("Dungeon Master (v1.2)(De).zip", "v1.2")]
    [InlineData("Dungeon Master.zip", "")]
    public void TryParse_reads_a_version_from_the_title_or_a_tag(string fileName, string expectedVersion)
    {
        Assert.True(GamebaseFileNameParser.TryParse(fileName, out GamebaseFileNameParts? parts));

        Assert.NotNull(parts);
        Assert.Equal(expectedVersion, parts.Version);
    }

    [Fact]
    public void TryParse_treats_19xx_as_no_year()
    {
        Assert.True(GamebaseFileNameParser.TryParse("Some Game (19xx)(Publisher).zip", out GamebaseFileNameParts? parts));

        Assert.NotNull(parts);
        Assert.Null(parts.Year);
    }

    [Fact]
    public void TryParse_defaults_an_untagged_name_to_english_retail_colour()
    {
        Assert.True(GamebaseFileNameParser.TryParse("Alpha Waves.zip", out GamebaseFileNameParts? parts));

        Assert.NotNull(parts);
        Assert.Equal(["En"], parts.CategoryValues[GamebaseTagCategories.Language]);
        Assert.Equal([GamebaseTagCategories.Retail], parts.CategoryValues[GamebaseTagCategories.Edition]);
        Assert.Equal([GamebaseTagCategories.Color], parts.CategoryValues[GamebaseTagCategories.Video]);
        Assert.Equal([GamebaseTagCategories.Plain], parts.CategoryValues[GamebaseTagCategories.Release]);
    }

    [Fact]
    public void TryParse_reports_a_tag_it_does_not_know_as_unrecognised_identity()
    {
        Assert.True(GamebaseFileNameParser.TryParse("Alpha Waves (Frobnicated).zip", out GamebaseFileNameParts? parts));

        Assert.NotNull(parts);
        Assert.Contains("Frobnicated", parts.IdentityTags);
        Assert.Contains("Frobnicated", parts.UnrecognisedTags);
    }

    [Fact]
    public void TryParse_does_not_treat_a_known_publisher_after_the_year_as_identity()
    {
        Assert.True(GamebaseFileNameParser.TryParse("Checkmate (1987)(Diamond)[!].zip", out GamebaseFileNameParts? parts));

        Assert.NotNull(parts);
        Assert.Empty(parts.UnrecognisedTags);
        Assert.Equal("Diamond", parts.Publisher);
        Assert.Equal("checkmate", parts.BaseGroupKey);
    }

    [Fact]
    public void TryParse_keeps_the_multi_disk_count_out_of_the_identity()
    {
        Assert.True(GamebaseFileNameParser.TryParse("Amberstar (1993)(Thalion)[3 Disks][!].zip", out GamebaseFileNameParts? parts));

        Assert.NotNull(parts);
        Assert.Equal(3, parts.FileNameDiskCount);
        Assert.Equal("amberstar", parts.BaseGroupKey);
    }

    [Fact]
    public void TryParse_fails_when_the_name_has_no_title()
    {
        Assert.False(GamebaseFileNameParser.TryParse("(1987)(Diamond).zip", out _));
    }
}
