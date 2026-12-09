using _1g1r_retroplay.Core.WHDLoad.Models;

namespace _1g1r_retroplay.Core.Tests;

public sealed class TitleNormalizerTests
{
    [Theory]
    [InlineData("Agony", "agony")]
    [InlineData("BeneathASteelSky", "beneathasteelsky")]
    [InlineData("Fire&Ice", "fireice")]
    [InlineData("IK+", "ikplus")]
    [InlineData("Lemmings 2", "lemmings2")]
    public void Normalize_lowercases_and_drops_non_alphanumerics(string title, string expected)
    {
        Assert.Equal(expected, TitleNormalizer.Normalize(title));
    }

    [Theory]
    [InlineData("AgonyDemo", "Agony")]
    [InlineData("DamagePreview", "Damage")]
    [InlineData("GhoulsNGhostsEnhanced", "GhoulsNGhosts")]
    [InlineData("Agony", "Agony")]
    public void StripEditionSuffix_removes_a_trailing_edition_word(string title, string expected)
    {
        Assert.Equal(expected, TitleNormalizer.StripEditionSuffix(title));
    }

    [Fact]
    public void StripEditionSuffix_keeps_numbered_demos_distinct()
    {
        Assert.Equal("BasketIslandDemo1", TitleNormalizer.StripEditionSuffix("BasketIslandDemo1"));
        Assert.Equal("LemmingsXmasDemo1991", TitleNormalizer.StripEditionSuffix("LemmingsXmasDemo1991"));
        Assert.NotEqual(
            TitleNormalizer.Normalize("BasketIslandDemo1"),
            TitleNormalizer.Normalize("BasketIslandDemo2"));
    }

    [Fact]
    public void Normalize_keeps_a_plus_title_distinct_from_its_plain_form()
    {
        Assert.NotEqual(TitleNormalizer.Normalize("IK"), TitleNormalizer.Normalize("IK+"));
    }

    [Theory]
    [InlineData("AgonyDemo", true)]
    [InlineData("BasketIslandDemo1", true)]
    [InlineData("LemmingsXmasDemo1991", true)]
    [InlineData("DamagePreview", true)]
    [InlineData("BoneCruncherEnhanced", false)]
    [InlineData("Demolition", false)]
    [InlineData("WrathOfTheDemon", false)]
    [InlineData("CadaverDemos", false)]
    [InlineData("Agony", false)]
    public void IsDemoOrPreview_only_matches_a_demo_or_preview_suffix(string title, bool expected)
    {
        Assert.Equal(expected, TitleNormalizer.IsDemoOrPreview(title));
    }

    [Fact]
    public void Normalize_rejects_null()
    {
        Assert.Throws<ArgumentNullException>(() => TitleNormalizer.Normalize(null!));
    }
}
