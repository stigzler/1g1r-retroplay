using _1g1r_retroplay.Core.GamebaseCPC.Models;
using _1g1r_retroplay.Core.GamebaseCPC.Parsing;
using _1g1r_retroplay.Core.GamebaseCPC.Selection;
using _1g1r_retroplay.Core.WHDLoad.Models;

namespace _1g1r_retroplay.Core.Tests;

public sealed class CpcTagStatisticsTests
{
    [Fact]
    public void Build_counts_the_flags_and_the_rows_without_a_file()
    {
        CpcTagStatistics statistics = CpcTagStatistics.Build(
        [
            Row(1, "Alpha (E)", "A\\Alpha (E).dsk", rating: 5) with { Playable = true, Original = true },
            Row(2, "Beta (F)", "B\\Beta (F).cdt", rating: 3) with { Classic = true, Favourite = true },
            Row(3, "Gamma (G)", "G\\Gamma (G).cpr", rating: 1) with { Adult = true },
            Row(4, "Delta (E)", string.Empty),
        ]);

        Assert.Equal(1, statistics.ClassicCount);
        Assert.Equal(1, statistics.FavouriteCount);
        Assert.Equal(1, statistics.AdultCount);
        Assert.Equal(1, statistics.PlayableCount);
        Assert.Equal(1, statistics.OriginalCount);
        Assert.Equal(0, statistics.CpcPlusCount);
        Assert.Equal(1, statistics.GamesWithoutFile);
    }

    [Fact]
    public void Build_orders_the_languages_by_the_default_priority_then_by_count()
    {
        CpcTagStatistics statistics = CpcTagStatistics.Build(
        [
            Row(1, "Alpha (E)", "A\\Alpha (E).dsk"),
            Row(2, "Beta (F)", "B\\Beta (F).cdt"),
            Row(3, "Gamma (F)", "G\\Gamma (F).cdt"),
            Row(4, "Delta (E)", "D\\Delta (E).dsk"),
            Row(5, "Epsilon (G)", "E\\Epsilon (G).dsk"),
            Row(6, "Zeta (I)", "Z\\Zeta (I).dsk"),
            Row(7, "Eta (I)", "E\\Eta (I).dsk"),
        ]);

        Assert.Equal(["E", "F", "G", "I"], statistics.Languages.Select(option => option.Value));
        Assert.Equal(2, statistics.Languages[0].ArchiveCount);
        Assert.Equal(2, statistics.Languages[3].ArchiveCount);
    }

    [Fact]
    public void Build_orders_the_media_by_the_default_priority()
    {
        CpcTagStatistics statistics = CpcTagStatistics.Build(
        [
            Row(1, "Alpha (E)", "A\\Alpha (E).cdt"),
            Row(2, "Beta (E)", "B\\Beta (E).dsk"),
            Row(3, "Gamma (E)", "G\\Gamma (E).cpr"),
        ]);

        Assert.Equal(["DSK", "CDT", "CPR"], statistics.Media.Select(option => option.Value));
    }

    [Fact]
    public void Build_counts_a_row_under_every_language_it_was_released_in()
    {
        CpcTagStatistics statistics = CpcTagStatistics.Build(
            [Row(1, "Alpha (E,F)", "A\\Alpha (E,F).dsk")]);

        Assert.Equal(["E", "F"], statistics.Languages.Select(option => option.Value));
        Assert.All(statistics.Languages, option => Assert.Equal(1, option.ArchiveCount));
    }

    [Fact]
    public void Build_counts_the_ratings_it_finds()
    {
        CpcTagStatistics statistics = CpcTagStatistics.Build(
        [
            Row(1, "Alpha (E)", "A\\Alpha (E).dsk", rating: 5),
            Row(2, "Beta (E)", "B\\Beta (E).dsk", rating: 5),
            Row(3, "Gamma (E)", "G\\Gamma (E).dsk", rating: 2),
        ]);

        Assert.Equal(2, statistics.Ratings[5]);
        Assert.Equal(1, statistics.Ratings[2]);
        Assert.False(statistics.Ratings.ContainsKey(4));
    }

    [Fact]
    public void Build_counts_the_cpc_plus_variants()
    {
        CpcTagStatistics statistics = CpcTagStatistics.Build(
        [
            Row(1, "Alpha (E) [CPC+]", "A\\Alpha (E) [CPC+].cpr"),
            Row(2, "Beta (E)", "B\\Beta (E).dsk"),
        ]);

        Assert.Equal(1, statistics.CpcPlusCount);
    }

    [Fact]
    public void Build_leaves_an_empty_collection_empty()
    {
        CpcTagStatistics statistics = CpcTagStatistics.Build([]);

        Assert.Empty(statistics.Languages);
        Assert.Empty(statistics.Media);
        Assert.Empty(statistics.Ratings);
        Assert.Equal(0, statistics.GamesWithoutFile);
    }

    [Fact]
    public void ForCategory_hands_the_priority_editor_the_values_and_their_counts()
    {
        CpcTagStatistics statistics = CpcTagStatistics.Build(
        [
            Row(1, "Alpha (E)", "A\\Alpha (E).dsk"),
            Row(2, "Beta (F)", "B\\Beta (F).cdt"),
            Row(3, "Gamma (E)", "G\\Gamma (E).dsk"),
        ]);

        IReadOnlyDictionary<string, TagStatistics> languages = statistics.ForCategory(CpcTagCategories.Language);

        Assert.Equal(2, languages["E"].ArchiveCount);
        Assert.Equal(1, languages["F"].ArchiveCount);
        Assert.All(languages.Values, value => Assert.Equal(CpcTagCategories.Language, value.CategoryKey));
    }

    [Fact]
    public void ForCategory_returns_an_empty_set_for_a_key_the_page_does_not_offer()
    {
        CpcTagStatistics statistics = CpcTagStatistics.Build([Row(1, "Alpha (E)", "A\\Alpha (E).dsk")]);

        Assert.Empty(statistics.ForCategory("publisher"));
    }

    private static CpcGame Row(int id, string name, string filename, int rating = 3)
    {
        (IReadOnlyList<string> languages, bool isCpcPlus) = CpcTitleNormalizer.ReadTags(name);

        return new CpcGame
        {
            Id = id,
            Name = name,
            Filename = filename,
            Rating = rating,
            Languages = languages,
            IsCpcPlus = isCpcPlus,
        };
    }
}
