using _1g1r_retroplay.Core.GamebaseCPC.Models;
using _1g1r_retroplay.Core.GamebaseCPC.Parsing;
using _1g1r_retroplay.Core.GamebaseCPC.Selection;

namespace _1g1r_retroplay.Core.Tests;

public sealed class CpcSelectorTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "cpc-select-" + Guid.NewGuid().ToString("N"));

    public CpcSelectorTests() => Directory.CreateDirectory(root);

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Mdb_mode_takes_every_row_that_names_a_file_on_disk()
    {
        Write("A", "Alpha (E).dsk");
        Write("B", "Beta (E).cdt");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria(),
            Row(1, "Alpha (E)", "A\\Alpha (E).dsk"),
            Row(2, "Beta (E)", "B\\Beta (E).cdt"));

        Assert.Equal(["Alpha (E)", "Beta (E)"], result.Selected.Select(set => set.Game.Name));
        Assert.Empty(result.Skipped);
    }

    [Fact]
    public void Mdb_mode_keeps_both_releases_of_one_title_because_it_never_ranks()
    {
        Write("A", "Alpha (E).dsk");
        Write("A", "Alpha (F).dsk");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria(),
            Row(1, "Alpha (E)", "A\\Alpha (E).dsk", rating: 2),
            Row(2, "Alpha (F)", "A\\Alpha (F).dsk", rating: 5));

        Assert.Equal(2, result.Selected.Count);
    }

    [Fact]
    public void Mdb_mode_reports_a_row_that_names_no_file()
    {
        CpcSelectionResult result = Select(new CpcSelectionCriteria(), Row(1, "Alpha (E)", string.Empty));

        Assert.Empty(result.Selected);
        CpcSkippedGame skipped = Assert.Single(result.Skipped);
        Assert.Contains("names no file", skipped.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Mdb_mode_reports_a_row_whose_file_is_not_in_the_collection()
    {
        CpcSelectionResult result = Select(new CpcSelectionCriteria(), Row(1, "Alpha (E)", "A\\Alpha (E).dsk"));

        Assert.Empty(result.Selected);
        CpcSkippedGame skipped = Assert.Single(result.Skipped);
        Assert.StartsWith("Not on disk:", skipped.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Mdb_mode_copies_one_file_once_even_when_two_rows_name_it()
    {
        // Expansion packs are stored as the base game's own disk, so the database names one file twice.
        Write("A", "Alpha (E).dsk");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria(),
            Row(1, "Alpha (E)", "A\\Alpha (E).dsk"),
            Row(2, "Alpha (E) (again)", "A\\Alpha (E).dsk"));

        Assert.Single(result.Selected);
        CpcSkippedGame skipped = Assert.Single(result.Skipped);
        Assert.Equal("Alpha (E) (again)", skipped.Game.Name);
        Assert.Contains("another row already provides", skipped.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void User_mode_also_reports_the_row_that_lost_a_shared_file()
    {
        Write("A", "Alpha (E).dsk");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria { Mode = CpcSelectionMode.User },
            Row(1, "Alpha (E)", "A\\Alpha (E).dsk"),
            Row(2, "Alpha (E) (again)", "A\\Alpha (E).dsk"));

        Assert.Single(result.Selected);
        Assert.Single(result.Skipped);
    }

    [Fact]
    public void Every_row_ends_up_either_selected_or_reported_as_skipped()
    {
        // The report is an audit trail, so a row must never vanish between the database and the output.
        Write("A", "Alpha (E).dsk");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria(),
            Row(1, "Alpha (E)", "A\\Alpha (E).dsk"),
            Row(2, "Alpha (E) (again)", "A\\Alpha (E).dsk"),
            Row(3, "Beta (E)", string.Empty),
            Row(4, "Gamma (E)", "G\\Gamma (E).dsk"));

        Assert.Equal(4, result.Selected.Count + result.Skipped.Count);
    }

    [Fact]
    public void Mdb_mode_pulls_the_other_parts_of_a_multi_disk_game_in_with_the_named_one()
    {
        Write("A", "Alpha (E) - Disk 1A.dsk");
        Write("A", "Alpha (E) - Disk 1B.dsk");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria(),
            Row(1, "Alpha (E)", "A\\Alpha (E) - Disk 1A.dsk"));

        CpcGameSet set = Assert.Single(result.Selected);
        Assert.Equal(2, set.Files.Count);
        Assert.Equal(1, result.MultiFileCount);
        Assert.Equal(2, result.FileCount);
    }

    [Fact]
    public void User_mode_drops_a_row_below_the_minimum_rating()
    {
        Write("A", "Alpha (E).dsk");
        Write("B", "Beta (E).dsk");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria { Mode = CpcSelectionMode.User, MinimumRating = 4 },
            Row(1, "Alpha (E)", "A\\Alpha (E).dsk", rating: 2),
            Row(2, "Beta (E)", "B\\Beta (E).dsk", rating: 4));

        Assert.Equal(["Beta (E)"], result.Selected.Select(set => set.Game.Name));
        Assert.Contains("below the minimum", Assert.Single(result.Skipped).Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void User_mode_keeps_a_release_that_is_missing_from_the_language_priority()
    {
        // The list orders the rows of one title; it is not a filter, so nothing is dropped for being unlisted.
        Write("A", "Alpha (G).dsk");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria { Mode = CpcSelectionMode.User, LanguagePriority = ["E"] },
            Row(1, "Alpha (G)", "A\\Alpha (G).dsk"));

        Assert.Single(result.Selected);
        Assert.Empty(result.Skipped);
    }

    [Fact]
    public void User_mode_drops_a_release_without_english_when_english_is_asked_for()
    {
        Write("A", "Alpha (G).dsk");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria { Mode = CpcSelectionMode.User, EnglishOnly = true },
            Row(1, "Alpha (G)", "A\\Alpha (G).dsk"));

        Assert.Empty(result.Selected);
        Assert.Contains("Released in G", Assert.Single(result.Skipped).Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void User_mode_keeps_a_multilingual_release_when_english_is_asked_for()
    {
        Write("A", "Alpha (E,F).dsk");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria { Mode = CpcSelectionMode.User, EnglishOnly = true },
            Row(1, "Alpha (E,F)", "A\\Alpha (E,F).dsk"));

        Assert.Single(result.Selected);
    }

    [Fact]
    public void User_mode_keeps_an_untagged_row_when_english_is_asked_for()
    {
        // The collection has rows whose name carries no language at all; dropping them would lose games.
        Write("A", "Alpha.dsk");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria { Mode = CpcSelectionMode.User, EnglishOnly = true },
            Row(1, "Alpha", "A\\Alpha.dsk"));

        Assert.Single(result.Selected);
    }

    [Fact]
    public void User_mode_drops_the_cpc_plus_variant_when_it_is_turned_off()
    {
        Write("A", "Alpha (E) [CPC+].cpr");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria { Mode = CpcSelectionMode.User, IncludeCpcPlus = false },
            Row(1, "Alpha (E) [CPC+]", "A\\Alpha (E) [CPC+].cpr"));

        Assert.Empty(result.Selected);
        Assert.Contains("6128 Plus", Assert.Single(result.Skipped).Reason, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("classic")]
    [InlineData("favourite")]
    [InlineData("playable")]
    [InlineData("original")]
    public void User_mode_keeps_only_rows_that_carry_the_flag_it_asks_for(string flag)
    {
        Write("A", "Alpha (E).dsk");

        CpcGame bare = Row(1, "Alpha (E)", "A\\Alpha (E).dsk") with { Playable = false, Original = false };
        CpcGame flagged = bare with
        {
            Classic = true,
            Favourite = true,
            Playable = true,
            Original = true,
        };

        CpcSelectionCriteria criteria = flag switch
        {
            "classic" => new CpcSelectionCriteria { Mode = CpcSelectionMode.User, ClassicOnly = true },
            "favourite" => new CpcSelectionCriteria { Mode = CpcSelectionMode.User, FavouritesOnly = true },
            "playable" => new CpcSelectionCriteria { Mode = CpcSelectionMode.User, PlayableOnly = true },
            _ => new CpcSelectionCriteria { Mode = CpcSelectionMode.User, OriginalOnly = true },
        };

        Assert.Empty(Select(criteria, bare).Selected);
        Assert.Single(Select(criteria, flagged).Selected);
    }

    [Fact]
    public void User_mode_drops_an_adult_title_when_adult_titles_are_excluded()
    {
        Write("A", "Alpha (E).dsk");

        CpcGame plain = Row(1, "Alpha (E)", "A\\Alpha (E).dsk");
        CpcGame adult = plain with { Adult = true };
        CpcSelectionCriteria criteria = new() { Mode = CpcSelectionMode.User, ExcludeAdult = true };

        Assert.Single(Select(criteria, plain).Selected);
        Assert.Empty(Select(criteria, adult).Selected);
    }

    [Fact]
    public void User_mode_keeps_every_release_of_a_title_unless_one_per_title_is_asked_for()
    {
        Write("A", "Alpha (E).dsk");
        Write("A", "Alpha (F).dsk");

        CpcSelectionCriteria criteria = new() { Mode = CpcSelectionMode.User };

        CpcSelectionResult result = Select(
            criteria,
            Row(1, "Alpha (E)", "A\\Alpha (E).dsk", rating: 3),
            Row(2, "Alpha (F)", "A\\Alpha (F).dsk", rating: 3));

        Assert.Equal(2, result.Selected.Count);
        Assert.Equal(0, result.DeduplicatedCount);
    }

    [Fact]
    public void User_mode_one_per_title_picks_the_better_language()
    {
        Write("A", "Alpha (E).dsk");
        Write("A", "Alpha (F).dsk");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria { Mode = CpcSelectionMode.User, OnePerTitle = true, LanguagePriority = ["E", "F"] },
            Row(1, "Alpha (E)", "A\\Alpha (E).dsk"),
            Row(2, "Alpha (F)", "A\\Alpha (F).dsk"));

        Assert.Equal("Alpha (E)", Assert.Single(result.Selected).Game.Name);
        Assert.Equal(1, result.DeduplicatedCount);
    }

    [Fact]
    public void User_mode_one_per_title_picks_the_preferred_medium()
    {
        Write("A", "Alpha (E).cdt");
        Write("A", "Alpha (E).dsk");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria { Mode = CpcSelectionMode.User, OnePerTitle = true, MediaPriority = ["dsk", "cdt"] },
            Row(1, "Alpha (E)", "A\\Alpha (E).cdt"),
            Row(2, "Alpha (E)", "A\\Alpha (E).dsk"));

        Assert.Equal(".dsk", Assert.Single(result.Selected).Game.Extension);
    }

    [Fact]
    public void User_mode_one_per_title_breaks_a_tie_on_rating()
    {
        Write("A", "Alpha (E).dsk");
        Write("A", "Alpha (F).dsk");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria
            {
                Mode = CpcSelectionMode.User,
                OnePerTitle = true,
                LanguagePriority = [],
                MediaPriority = [],
            },
            Row(1, "Alpha (E)", "A\\Alpha (E).dsk", rating: 2),
            Row(2, "Alpha (F)", "A\\Alpha (F).dsk", rating: 5));

        Assert.Equal("Alpha (F)", Assert.Single(result.Selected).Game.Name);
    }

    [Fact]
    public void User_mode_one_per_title_keeps_two_different_games()
    {
        Write("A", "Alpha (E).dsk");
        Write("B", "Beta (E).dsk");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria { Mode = CpcSelectionMode.User, OnePerTitle = true },
            Row(1, "Alpha (E)", "A\\Alpha (E).dsk"),
            Row(2, "Beta (E)", "B\\Beta (E).dsk"));

        Assert.Equal(2, result.Selected.Count);
        Assert.Equal(0, result.DeduplicatedCount);
    }

    [Fact]
    public void The_result_counts_the_files_and_the_bytes_it_will_copy()
    {
        Write("A", "Alpha (E) - Disk 1A.dsk");
        Write("A", "Alpha (E) - Disk 1B.dsk");
        Write("B", "Beta (E).cdt");

        CpcSelectionResult result = Select(
            new CpcSelectionCriteria(),
            Row(1, "Alpha (E)", "A\\Alpha (E) - Disk 1A.dsk"),
            Row(2, "Beta (E)", "B\\Beta (E).cdt"));

        Assert.Equal(2, result.Selected.Count);
        Assert.Equal(1, result.MultiFileCount);
        Assert.Equal(1, result.SingleFileCount);
        Assert.Equal(3, result.FileCount);
        Assert.True(result.TotalBytes > 0);
    }

    private CpcSelectionResult Select(CpcSelectionCriteria criteria, params CpcGame[] games) =>
        CpcSelector.Select(games, CpcLibraryIndex.Build(root), criteria);

    private void Write(string folder, string fileName)
    {
        string directory = Path.Combine(root, folder);
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, fileName), fileName);
    }

    private static CpcGame Row(int id, string name, string filename, int rating = 3) => new()
    {
        Id = id,
        Name = name,
        Filename = filename,
        Rating = rating,
        Playable = true,
        Original = true,
        Languages = CpcTitleNormalizer.ReadTags(name).Languages,
        IsCpcPlus = CpcTitleNormalizer.ReadTags(name).IsCpcPlus,
    };
}
