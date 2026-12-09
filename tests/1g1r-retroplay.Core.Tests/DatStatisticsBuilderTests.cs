using _1g1r_retroplay.Core.WHDLoad.Models;
using _1g1r_retroplay.Core.WHDLoad.Parsing;
using _1g1r_retroplay.Core.WHDLoad.Selection;
using _1g1r_retroplay.Core.WHDLoad.Tags;

namespace _1g1r_retroplay.Core.Tests;

public sealed class DatStatisticsBuilderTests
{
    [Fact]
    public void Build_counts_archives_and_games()
    {
        DatStatistics statistics = DatStatisticsBuilder.Build(
            [
                Archive("Agony_v2.1.lha"),
                Archive("Agony_v2.1_De.lha"),
                Archive("Banshee_v3.3.lha"),
            ]);

        Assert.Equal(3, statistics.ArchiveCount);
        Assert.Equal(2, statistics.GroupCount);
        Assert.Equal(0, statistics.UnparsedFileNameCount);
    }

    [Fact]
    public void Build_reports_the_unparsed_file_name_count()
    {
        DatStatistics statistics = DatStatisticsBuilder.Build([Archive("Agony_v2.1.lha")], unparsedFileNameCount: 7);

        Assert.Equal(7, statistics.UnparsedFileNameCount);
    }

    [Fact]
    public void Build_counts_implicit_english_for_untagged_archives()
    {
        DatStatistics statistics = DatStatisticsBuilder.Build(
            [
                Archive("Agony_v2.1.lha"),
                Archive("Banshee_v3.3_De.lha"),
            ]);

        TagStatistics english = Find(statistics, TagCategories.Language, "En");
        Assert.Equal(1, english.ArchiveCount);
        Assert.Equal(1, english.GroupCount);

        TagStatistics german = Find(statistics, TagCategories.Language, "De");
        Assert.Equal(1, german.ArchiveCount);
    }

    [Fact]
    public void Build_does_not_double_count_english_when_it_is_tagged()
    {
        DatStatistics statistics = DatStatisticsBuilder.Build([Archive("Agony_v2.1_En.lha")]);

        Assert.Equal(1, Find(statistics, TagCategories.Language, "En").ArchiveCount);
    }

    [Fact]
    public void Build_counts_joined_language_tags_separately()
    {
        DatStatistics statistics = DatStatisticsBuilder.Build([Archive("Agony_v2.1_EnFrDe.lha")]);

        Assert.Equal(1, Find(statistics, TagCategories.Language, "En").ArchiveCount);
        Assert.Equal(1, Find(statistics, TagCategories.Language, "Fr").ArchiveCount);
        Assert.Equal(1, Find(statistics, TagCategories.Language, "De").ArchiveCount);
    }

    [Fact]
    public void Build_counts_games_per_value_not_just_archives()
    {
        DatStatistics statistics = DatStatisticsBuilder.Build(
            [
                Archive("Agony_v2.1_AGA.lha"),
                Archive("Agony_v2.1_AGA_1653.lha"),
                Archive("Banshee_v3.3_AGA.lha"),
            ]);

        TagStatistics aga = Find(statistics, TagCategories.System, "AGA");
        Assert.Equal(3, aga.ArchiveCount);
        Assert.Equal(2, aga.GroupCount);
    }

    [Fact]
    public void Build_counts_release_and_pre_release_versions()
    {
        DatStatistics statistics = DatStatisticsBuilder.Build(
            [
                Archive("Agony_v2.1.lha"),
                Archive("Banshee_v3.3Beta.lha"),
            ]);

        Assert.Equal(1, Find(statistics, TagCategories.Version, "Release").ArchiveCount);
        Assert.Equal(1, Find(statistics, TagCategories.Version, "PreRelease").ArchiveCount);
    }

    [Fact]
    public void Build_reports_unclassified_tags()
    {
        DatStatistics statistics = DatStatisticsBuilder.Build([Archive("Agony_v2.1_MysteryTag.lha")]);

        Assert.Equal(["MysteryTag"], statistics.UnclassifiedTags);
    }

    [Fact]
    public void Build_orders_the_catalogue_by_descending_archive_count()
    {
        DatStatistics statistics = DatStatisticsBuilder.Build(
            [
                Archive("Agony_v2.1_AGA.lha"),
                Archive("Banshee_v3.3_AGA.lha"),
                Archive("Zool_v1.0_CD32.lha"),
            ]);

        int[] counts = statistics.TagStatistics.Select(tag => tag.ArchiveCount).ToArray();
        Assert.Equal(counts.OrderByDescending(count => count), counts);
    }

    [Fact]
    public void Build_counts_the_implied_PAL_region()
    {
        DatStatistics statistics = DatStatisticsBuilder.Build(
            [
                Archive("Agony_v2.1.lha"),
                Archive("Banshee_v3.3_NTSC.lha"),
            ]);

        Assert.Equal(1, Find(statistics, TagCategories.Video, "PAL").ArchiveCount);
        Assert.Equal(1, Find(statistics, TagCategories.Video, "NTSC").ArchiveCount);
    }

    [Fact]
    public void Build_does_not_count_PAL_for_an_NTSC_archive()
    {
        DatStatistics statistics = DatStatisticsBuilder.Build([Archive("Banshee_v3.3_NTSC.lha")]);

        Assert.DoesNotContain(statistics.TagStatistics, tag =>
            string.Equals(tag.CategoryKey, TagCategories.Video, StringComparison.OrdinalIgnoreCase)
            && string.Equals(tag.Value, "PAL", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Build_rejects_a_null_archive_collection()
    {
        Assert.Throws<ArgumentNullException>(() => DatStatisticsBuilder.Build(null!));
    }

    [Fact]
    public void Build_counts_the_implied_ECS_OCS_chipset()
    {
        DatStatistics statistics = DatStatisticsBuilder.Build(
            [
                Archive("Agony_v2.1.lha"),
                Archive("Banshee_v3.3_AGA.lha"),
            ]);

        Assert.Equal(1, Find(statistics, TagCategories.System, "ECS/OCS").ArchiveCount);
        Assert.Equal(1, Find(statistics, TagCategories.System, "AGA").ArchiveCount);
    }

    [Fact]
    public void Build_counts_the_no_tag_entry_for_axes_that_rank_it()
    {
        DatStatistics statistics = DatStatisticsBuilder.Build(
            [
                Archive("Agony_v2.1.lha"),
                Archive("Banshee_v3.3_512k.lha"),
            ]);

        TagStatistics noTag = Find(statistics, TagCategories.Memory, TagCategories.NoTag);
        Assert.Equal(1, noTag.ArchiveCount);
        Assert.Equal(1, noTag.GroupCount);
    }

    [Fact]
    public void Build_does_not_count_the_no_tag_entry_for_an_axis_that_has_no_such_entry()
    {
        DatStatistics statistics = DatStatisticsBuilder.Build([Archive("Agony_v2.1.lha")]);

        Assert.DoesNotContain(statistics.TagStatistics, tag =>
            string.Equals(tag.CategoryKey, TagCategories.System, StringComparison.OrdinalIgnoreCase)
            && string.Equals(tag.Value, TagCategories.NoTag, StringComparison.OrdinalIgnoreCase));
    }

    private static TagStatistics Find(DatStatistics statistics, string categoryKey, string value) =>
        Assert.Single(statistics.TagStatistics, tag =>
            string.Equals(tag.CategoryKey, categoryKey, StringComparison.OrdinalIgnoreCase)
            && string.Equals(tag.Value, value, StringComparison.OrdinalIgnoreCase));

    private static WHDLoadArchive Archive(string fileName) =>
        WhdLoadFileNameParser.TryCreateArchive(fileName)
        ?? throw new InvalidOperationException($"Could not parse '{fileName}'.");
}
