using _1g1r_retroplay.Core.GamebaseST.Tags;
using _1g1r_retroplay.Core.WHDLoad.Tags;

namespace _1g1r_retroplay.Core.Tests;

public sealed class GamebaseTagClassifierTests
{
    [Theory]
    [InlineData("6 to 8s")]
    [InlineData("Under 5s")]
    [InlineData("Over 8s")]
    [InlineData("Demo")]
    [InlineData("Beta")]
    [InlineData("SW")]
    [InlineData("PD")]
    [InlineData("Datadisk")]
    [InlineData("Mission Disk 1")]
    [InlineData("1987")]
    public void Classify_keeps_identity_tags_in_the_key(string tag)
    {
        Assert.Equal(GamebaseTagRole.Identity, GamebaseTagClassifier.Classify(tag).Role);
    }

    [Theory]
    [InlineData("!")]
    [InlineData("a")]
    [InlineData("a2")]
    [InlineData("b")]
    [InlineData("f")]
    [InlineData("t")]
    [InlineData("t +5")]
    [InlineData("cr Automation")]
    [InlineData("Original")]
    [InlineData("Pasti Original")]
    public void Classify_treats_release_noise_as_release(string tag)
    {
        Assert.Equal(GamebaseTagRole.Release, GamebaseTagClassifier.Classify(tag).Role);
    }

    [Theory]
    [InlineData("Diamond")]
    [InlineData("Rainbird")]
    [InlineData("Coktel Vision")]
    [InlineData("Hit Disks Volume 1")]
    [InlineData("Atari ST Review")]
    public void Classify_treats_publishers_compilations_and_magazines_as_catalog(string tag)
    {
        Assert.Equal(GamebaseTagRole.Catalog, GamebaseTagClassifier.Classify(tag).Role);
    }

    [Theory]
    [InlineData("De")]
    [InlineData("Fr")]
    [InlineData("M3")]
    [InlineData("En-De")]
    [InlineData("v1.2")]
    [InlineData("v.96 variant 1")]
    [InlineData("v.96 variant 2")]
    [InlineData("v2.1")]
    [InlineData("Mono")]
    [InlineData("High Res Version")]
    [InlineData("512k")]
    [InlineData("Kixx")]
    public void Classify_treats_ranking_hints_as_preference(string tag)
    {
        Assert.Equal(GamebaseTagRole.Preference, GamebaseTagClassifier.Classify(tag).Role);
    }

    [Theory]
    [InlineData("v.96 variant 1", "v0.96 variant 1")]
    [InlineData("V.96", "v0.96")]
    [InlineData("v2.1", "v2.1")]
    [InlineData("", "")]
    public void NormalizeVersionText_restores_the_missing_leading_digit(string raw, string expected)
    {
        Assert.Equal(expected, GamebaseTagClassifier.NormalizeVersionText(raw));
    }

    [Fact]
    public void Classify_falls_back_to_identity_for_an_unknown_tag()
    {
        GamebaseTagClassification classification = GamebaseTagClassifier.Classify("Frobnicated");

        Assert.Equal(GamebaseTagRole.Identity, classification.Role);
        Assert.False(classification.IsRecognised);
    }

    [Fact]
    public void Classify_treats_an_unknown_tag_after_the_year_as_a_publisher()
    {
        GamebaseTagClassification classification = GamebaseTagClassifier.Classify("Some Unknown Studio", followsYear: true);

        Assert.Equal(GamebaseTagRole.Catalog, classification.Role);
        Assert.True(classification.IsRecognised);
    }

    [Fact]
    public void Classify_reads_a_multi_language_tag_as_english_too()
    {
        GamebaseTagClassification classification = GamebaseTagClassifier.Classify("M3");

        Assert.Contains(
            classification.Assignments,
            assignment => assignment.CategoryKey == GamebaseTagCategories.Language && assignment.Value == "En");
        Assert.Contains(
            classification.Assignments,
            assignment => assignment.CategoryKey == GamebaseTagCategories.Language
                && assignment.Value == GamebaseTagCategories.MultiLanguage);
    }

    [Fact]
    public void Classify_splits_crack_groups()
    {
        GamebaseTagClassification classification = GamebaseTagClassifier.Classify("cr Automation & Replicants");

        string[] groups = [.. classification.Assignments
            .Where(assignment => assignment.CategoryKey == GamebaseTagCategories.CrackGroup)
            .Select(assignment => assignment.Value)];

        Assert.Equal(["Automation", "Replicants"], groups);
    }

    [Fact]
    public void Classify_normalises_a_misspelt_crack_group()
    {
        GamebaseTagClassification classification = GamebaseTagClassifier.Classify("cr Engima");

        Assert.Contains(
            classification.Assignments,
            assignment => assignment.CategoryKey == GamebaseTagCategories.CrackGroup && assignment.Value == "Enigma");
    }

    [Theory]
    [InlineData(new[] { "Cracked", "Verified" }, "Cracked")]
    [InlineData(new[] { "Verified" }, "Verified")]
    [InlineData(new[] { "Original" }, "Original")]
    [InlineData(new[] { "Alt" }, "Alt")]
    [InlineData(new[] { "Bad" }, "Bad")]
    [InlineData(new string[0], "Plain")]
    public void ResolveRelease_picks_the_most_playable_flag(string[] values, string expected)
    {
        Assert.Equal(expected, GamebaseTagClassifier.ResolveRelease(values));
    }

    [Fact]
    public void Classify_ignores_a_known_hardware_note()
    {
        GamebaseTagClassification classification = GamebaseTagClassifier.Classify("Loriciel's Gun Required");

        Assert.Equal(GamebaseTagRole.Catalog, classification.Role);
        Assert.True(classification.IsRecognised);
    }

    [Fact]
    public void Classify_marks_the_alternate_spellings_of_original_as_original()
    {
        foreach (string spelling in new[] { "Pasti Orginal", "Past Original", "Orignial" })
        {
            GamebaseTagClassification classification = GamebaseTagClassifier.Classify(spelling);

            Assert.Contains(
                classification.Assignments,
                assignment => assignment.CategoryKey == GamebaseTagCategories.Release
                    && assignment.Value == GamebaseTagCategories.Original);
        }
    }
}
