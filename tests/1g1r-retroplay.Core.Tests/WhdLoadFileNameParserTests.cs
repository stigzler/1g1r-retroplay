using _1g1r_retroplay.Core.WHDLoad.Models;
using _1g1r_retroplay.Core.WHDLoad.Parsing;
using _1g1r_retroplay.Core.WHDLoad.Tags;

namespace _1g1r_retroplay.Core.Tests;

public sealed class WhdLoadFileNameParserTests
{
    [Theory]
    [InlineData("Agony_v2.1_0960.lha", "Agony", "2.1")]
    [InlineData("Banshee_v3.3_AGA_0633.lha", "Banshee", "3.3")]
    [InlineData("IK+_v1.8_2063.lha", "IK+", "1.8")]
    [InlineData("JimPower_v3.0-B_0068.lha", "JimPower", "3.0-B")]
    [InlineData("Apidya_v2.05_Kaiko_0764.lha", "Apidya", "2.05")]
    [InlineData("1000ccTurbo_v1.0.lha", "1000ccTurbo", "1.0")]
    [InlineData("ChaosStrikesBack_v1.0.lzx", "ChaosStrikesBack", "1.0")]
    public void TryParse_reads_title_and_version(string fileName, string expectedTitle, string expectedVersion)
    {
        Assert.True(WhdLoadFileNameParser.TryParse(fileName, out WHDLoadFileParts? parts));

        Assert.NotNull(parts);
        Assert.Equal(expectedTitle, parts.Title);
        Assert.Equal(expectedVersion, parts.Version);
    }

    [Fact]
    public void TryParse_separates_tags_from_ids()
    {
        Assert.True(WhdLoadFileNameParser.TryParse("1869_v1.0_De_AGA_1653.lha", out WHDLoadFileParts? parts));

        Assert.NotNull(parts);
        Assert.Equal(["De", "AGA"], parts.Tags);
        Assert.Equal(["1653"], parts.Ids);
    }

    [Fact]
    public void TryParse_splits_joined_ids()
    {
        Assert.True(WhdLoadFileNameParser.TryParse("SomeGame_v1.0_1360&0980.lha", out WHDLoadFileParts? parts));

        Assert.NotNull(parts);
        Assert.Equal(["1360", "0980"], parts.Ids);
        Assert.Empty(parts.Tags);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Agony.lha")]
    [InlineData("Agony_v.lha")]
    [InlineData("Agony_v2.1.zip")]
    public void TryParse_rejects_names_that_are_not_whdload_archives(string? fileName)
    {
        Assert.False(WhdLoadFileNameParser.TryParse(fileName, out WHDLoadFileParts? parts));
        Assert.Null(parts);
    }

    [Fact]
    public void TryCreateArchive_defaults_language_to_english_when_untagged()
    {
        WHDLoadArchive? archive = WhdLoadFileNameParser.TryCreateArchive("Agony_v2.1_0960.lha");

        Assert.NotNull(archive);
        Assert.True(archive.HasCategoryValue("language", "En"));
        Assert.Equal("agony", archive.GroupKey);
    }

    [Fact]
    public void TryCreateArchive_does_not_default_language_when_a_language_tag_exists()
    {
        WHDLoadArchive? archive = WhdLoadFileNameParser.TryCreateArchive("1869_v1.2_Pl.lha");

        Assert.NotNull(archive);
        Assert.True(archive.HasCategoryValue("language", "Pl"));
        Assert.False(archive.HasCategoryValue("language", "En"));
    }

    [Fact]
    public void TryCreateArchive_maps_tags_to_categories()
    {
        WHDLoadArchive? archive = WhdLoadFileNameParser.TryCreateArchive(
            "Banshee_v3.3_AGA_0633.lha",
            1234,
            "crc",
            "md5",
            "sha1",
            "7");

        Assert.NotNull(archive);
        Assert.True(archive.HasCategoryValue("system", "AGA"));
        Assert.Equal(1234, archive.Size);
        Assert.Equal("crc", archive.Crc);
        Assert.Equal("md5", archive.Md5);
        Assert.Equal("sha1", archive.Sha1);
        Assert.Equal("7", archive.MachineName);
    }

    [Fact]
    public void TryCreateArchive_returns_null_for_an_unparsable_name()
    {
        Assert.Null(WhdLoadFileNameParser.TryCreateArchive("readme.txt"));
    }

    [Fact]
    public void TryCreateArchive_defaults_the_region_to_PAL()
    {
        WHDLoadArchive archive = Create("Agony_v2.1.lha");

        Assert.Equal(["PAL"], archive.CategoryValues[TagCategories.Video]);
    }

    [Fact]
    public void TryCreateArchive_keeps_NTSC_without_adding_PAL()
    {
        WHDLoadArchive archive = Create("Agony_v2.1_NTSC.lha");

        Assert.Equal(["NTSC"], archive.CategoryValues[TagCategories.Video]);
    }

    [Fact]
    public void TryCreateArchive_adds_PAL_alongside_a_resolution_tag()
    {
        WHDLoadArchive archive = Create("Agony_v2.1_HiRes.lha");

        Assert.Equal(["HiRes", "PAL"], archive.CategoryValues[TagCategories.Video]);
    }

    [Fact]
    public void TryCreateArchive_defaults_the_chipset_to_ECS_OCS()
    {
        WHDLoadArchive archive = Create("Lemmings_v1.3_0321.lha");

        Assert.Equal(["ECS/OCS"], archive.CategoryValues[TagCategories.System]);
    }

    [Fact]
    public void TryCreateArchive_keeps_an_explicit_chipset_tag()
    {
        Assert.Equal(["AGA"], Create("TurricanII_v1.2_AGA_0245.lha").CategoryValues[TagCategories.System]);
        Assert.Equal(["Arcadia"], Create("RoadWars_v0.1_Arcadia.lha").CategoryValues[TagCategories.System]);
        Assert.Equal(["ECS/OCS"], Create("Lemmings_v1.3_NONAGA.lha").CategoryValues[TagCategories.System]);
    }

    private static WHDLoadArchive Create(string fileName) =>
        WhdLoadFileNameParser.TryCreateArchive(fileName)
        ?? throw new InvalidOperationException($"Could not parse '{fileName}'.");
}
