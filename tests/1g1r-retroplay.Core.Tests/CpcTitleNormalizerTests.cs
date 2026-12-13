using _1g1r_retroplay.Core.GamebaseCPC.Parsing;

namespace _1g1r_retroplay.Core.Tests;

public sealed class CpcTitleNormalizerTests
{
    [Theory]
    [InlineData("Hero Quest (E,F)", new[] { "E", "F" })]
    [InlineData("2112 AD (E,F,G,S)", new[] { "E", "F", "G", "S" })]
    [InlineData("Sorcerer (E)", new[] { "E" })]
    [InlineData("Sorcerer (E/F)", new[] { "E", "F" })]
    [InlineData("Sorcerer", new string[0])]
    [InlineData("Something (19xx)", new string[0])]
    [InlineData("Something (Disk 1)", new string[0])]
    public void ReadTags_reads_the_language_codes_out_of_a_name(string name, string[] expected)
    {
        Assert.Equal(expected, CpcTitleNormalizer.ReadTags(name).Languages);
    }

    [Theory]
    [InlineData("Hero Quest (E) [CPC+]", true)]
    [InlineData("Hero Quest (E)", false)]
    [InlineData("Hero Quest (E) [cpc+]", true)]
    public void ReadTags_spotlights_the_cpc_plus_variant(string name, bool expected)
    {
        Assert.Equal(expected, CpcTitleNormalizer.ReadTags(name).IsCpcPlus);
    }

    [Fact]
    public void ReadTags_returns_nothing_for_an_empty_name()
    {
        (IReadOnlyList<string> languages, bool isCpcPlus) = CpcTitleNormalizer.ReadTags("  ");

        Assert.Empty(languages);
        Assert.False(isCpcPlus);
    }

    [Theory]
    [InlineData("Hero Quest (E,F)", "HERO QUEST")]
    [InlineData("Hero Quest (E) [CPC+]", "HERO QUEST")]
    [InlineData("4 Mercenaires (E), Les", "LES 4 MERCENAIRES")]
    [InlineData("Bard's Tale, The (E)", "THE BARD'S TALE")]
    [InlineData("Sorcerer", "SORCERER")]
    [InlineData("3D Grand Prix (E)", "3D GRAND PRIX")]
    public void NormalizeTitle_reduces_a_name_to_the_title_releases_share(string name, string expected)
    {
        Assert.Equal(expected, CpcTitleNormalizer.NormalizeTitle(name));
    }

    [Fact]
    public void NormalizeTitle_meets_case_insensitively_where_the_collection_disagrees_with_itself()
    {
        Assert.Equal(
            CpcTitleNormalizer.NormalizeTitle("Teach Yourself Amstrad BASIC - A Tutorial Guide - Part 1 (E)"),
            CpcTitleNormalizer.NormalizeTitle("Teach Yourself Amstrad Basic - A Tutorial Guide - Part 1 (E)"));
    }

    [Fact]
    public void NormalizeTitle_keeps_a_parenthesised_segment_that_is_not_a_language()
    {
        Assert.Equal("1000 BORNES (NOVTECH)", CpcTitleNormalizer.NormalizeTitle("1000 Bornes (Novtech)"));
    }

    [Fact]
    public void NormalizeTitle_collapses_whitespace_left_by_a_removed_tag()
    {
        Assert.Equal("HERO QUEST", CpcTitleNormalizer.NormalizeTitle("  Hero   Quest   (E)  "));
    }

    [Fact]
    public void NormalizeTitle_returns_nothing_for_an_empty_name()
    {
        Assert.Empty(CpcTitleNormalizer.NormalizeTitle(null));
    }

    [Fact]
    public void NormalizeTitle_keeps_two_parts_of_one_tutorial_apart()
    {
        Assert.NotEqual(
            CpcTitleNormalizer.NormalizeTitle("Teach Yourself Amstrad Basic - A Tutorial Guide - Part 1 (E)"),
            CpcTitleNormalizer.NormalizeTitle("Teach Yourself Amstrad Basic - A Tutorial Guide - Part 2 (E)"));
    }
}
