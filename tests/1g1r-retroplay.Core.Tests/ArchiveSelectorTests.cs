using _1g1r_retroplay.Core.WHDLoad.Models;
using _1g1r_retroplay.Core.WHDLoad.Parsing;
using _1g1r_retroplay.Core.WHDLoad.Selection;
using _1g1r_retroplay.Core.WHDLoad.Tags;

namespace _1g1r_retroplay.Core.Tests;

public sealed class ArchiveSelectorTests
{
    [Fact]
    public void Select_keeps_one_archive_per_game()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("Agony_v1.0.lha"),
                Archive("Agony_v2.1_0960.lha"),
            ],
            NoPriorities());

        SelectionGroup group = Assert.Single(result.Groups);
        Assert.Equal(2, group.Archives.Count);
        WHDLoadArchive selected = Assert.Single(result.Selected);
        Assert.Equal("Agony_v2.1_0960.lha", selected.FileName);
    }

    [Fact]
    public void Select_prefers_the_first_matching_priority_value()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("Agony_v2.1_De.lha"),
                Archive("Agony_v2.1.lha"),
            ],
            Priorities((TagCategories.Language, ["En", "De"])));

        Assert.Equal("Agony_v2.1.lha", Assert.Single(result.Selected).FileName);
    }

    [Fact]
    public void Select_reverses_the_outcome_when_the_priority_order_is_reversed()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("Agony_v2.1_De.lha"),
                Archive("Agony_v2.1.lha"),
            ],
            Priorities((TagCategories.Language, ["De", "En"])) with { ExcludeNonEnglish = false });

        Assert.Equal("Agony_v2.1_De.lha", Assert.Single(result.Selected).FileName);
    }

    [Fact]
    public void Select_ranks_an_archive_without_the_tag_after_one_that_has_it()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("Banshee_v3.3.lha"),
                Archive("Banshee_v3.3_AGA.lha"),
            ],
            Priorities((TagCategories.System, ["AGA"])));

        Assert.Equal("Banshee_v3.3_AGA.lha", Assert.Single(result.Selected).FileName);
    }

    [Fact]
    public void Select_treats_an_untagged_archive_as_ECS_OCS()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("RoadWars_v1.1.lha"),
                Archive("RoadWars_v0.1_Arcadia.lha"),
            ],
            SelectionCriteria.Default);

        Assert.Equal("RoadWars_v1.1.lha", Assert.Single(result.Selected).FileName);
    }

    [Fact]
    public void Select_ranks_an_untagged_archive_at_the_no_tag_entry()
    {
        WHDLoadArchive[] archives =
        [
            Archive("Agony_v2.1.lha"),
            Archive("Agony_v2.1_512k.lha"),
        ];

        Assert.Equal(
            "Agony_v2.1.lha",
            Assert.Single(ArchiveSelector.Select(archives, Priorities((TagCategories.Memory, [TagCategories.NoTag, "512k"]))).Selected).FileName);

        Assert.Equal(
            "Agony_v2.1_512k.lha",
            Assert.Single(ArchiveSelector.Select(archives, Priorities((TagCategories.Memory, ["512k", TagCategories.NoTag]))).Selected).FileName);
    }

    [Fact]
    public void Select_ranks_an_unlisted_value_after_the_no_tag_entry()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("Agony_v2.1.lha"),
                Archive("Agony_v2.1_2MB.lha"),
            ],
            Priorities((TagCategories.Memory, [TagCategories.NoTag, "512k"])));

        Assert.Equal("Agony_v2.1.lha", Assert.Single(result.Selected).FileName);
    }

    [Fact]
    public void Select_prefers_a_plain_release_over_a_cut_down_memory_build()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("Flashback_v3.5.lha"),
                Archive("Flashback_v3.5_LowMem_1163.lha"),
            ],
            SelectionCriteria.Default);

        Assert.Equal("Flashback_v3.5.lha", Assert.Single(result.Selected).FileName);
    }

    [Fact]
    public void Select_prefers_a_plain_release_over_a_stripped_audio_build()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("AlienBreed3D_v1.3_AGA.lha"),
                Archive("AlienBreed3D_v1.3_NoMusic_AGA.lha"),
            ],
            SelectionCriteria.Default);

        Assert.Equal("AlienBreed3D_v1.3_AGA.lha", Assert.Single(result.Selected).FileName);
    }

    [Fact]
    public void Select_prefers_a_plain_release_over_a_variant_edition()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("BlackDawn2_v1.2.lha"),
                Archive("BlackDawn2_v1.2_Shareware.lha"),
            ],
            SelectionCriteria.Default);

        Assert.Equal("BlackDawn2_v1.2.lha", Assert.Single(result.Selected).FileName);
    }

    [Fact]
    public void Select_prefers_an_enhanced_edition_over_a_plain_release()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("Agony_v2.1.lha"),
                Archive("Agony_v2.1_Enhanced.lha"),
            ],
            SelectionCriteria.Default);

        Assert.Equal("Agony_v2.1_Enhanced.lha", Assert.Single(result.Selected).FileName);
    }

    [Fact]
    public void Select_applies_priorities_before_the_version_tie_break()
    {        WHDLoadArchive[] archives =
        [
            Archive("Banshee_v3.3_AGA.lha"),
            Archive("Banshee_v3.4.lha"),
        ];

        Assert.Equal(
            "Banshee_v3.4.lha",
            Assert.Single(ArchiveSelector.Select(archives, NoPriorities()).Selected).FileName);

        Assert.Equal(
            "Banshee_v3.3_AGA.lha",
            Assert.Single(ArchiveSelector.Select(archives, Priorities((TagCategories.System, ["AGA"]))).Selected).FileName);
    }

    [Fact]
    public void Select_can_ignore_the_version_tie_break()
    {
        WHDLoadArchive[] archives =
        [
            Archive("Agony_v1.0.lha"),
            Archive("Agony_v2.1.lha"),
        ];

        SelectionCriteria criteria = NoPriorities() with { PreferLatestVersion = false };
        SelectionResult result = ArchiveSelector.Select(archives, criteria);

        Assert.Equal("Agony_v1.0.lha", Assert.Single(result.Selected).FileName);
    }

    [Fact]
    public void Select_prefers_a_release_over_a_pre_release_when_the_version_axis_says_so()
    {
        WHDLoadArchive[] archives =
        [
            Archive("Agony_v1.0Beta.lha"),
            Archive("Agony_v1.0.lha"),
        ];

        Assert.Equal(
            "Agony_v1.0.lha",
            Assert.Single(ArchiveSelector.Select(archives, Priorities((TagCategories.Version, ["Release", "PreRelease"]))).Selected).FileName);

        Assert.Equal(
            "Agony_v1.0Beta.lha",
            Assert.Single(ArchiveSelector.Select(archives, Priorities((TagCategories.Version, ["PreRelease", "Release"]))).Selected).FileName);
    }

    [Fact]
    public void Select_excludes_demos_and_previews_by_default()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("Agony_v2.1.lha"),
                Archive("AgonyDemo_v1.0.lha"),
            ],
            NoPriorities());

        Assert.Equal("Agony_v2.1.lha", Assert.Single(result.Selected).FileName);
        Assert.True(ArchiveSelector.IsFilteredOut(Archive("AgonyDemo_v1.0.lha"), SelectionCriteria.Default));
    }

    [Fact]
    public void Select_keeps_demos_when_the_exclusion_is_turned_off()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("Agony_v2.1.lha"),
                Archive("AgonyDemo_v1.0.lha"),
            ],
            NoPriorities() with { ExcludeDemos = false, OnePerGroup = false });

        Assert.Equal(2, result.Selected.Count);
    }

    [Fact]
    public void Select_drops_a_game_that_only_exists_as_a_demo()
    {
        SelectionResult result = ArchiveSelector.Select([Archive("NuxeliaDemo_v1.0_AGA.lha")], NoPriorities());

        Assert.Single(result.Groups);
        Assert.Empty(result.Selected);
    }

    [Fact]
    public void Select_returns_every_archive_when_one_per_group_is_off()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("Agony_v2.1_De.lha"),
                Archive("Agony_v2.1.lha"),
                Archive("Banshee_v3.3_AGA.lha"),
            ],
            NoPriorities() with { OnePerGroup = false, ExcludeNonEnglish = false });

        Assert.Equal(3, result.Selected.Count);
        Assert.Equal(["Agony_v2.1.lha", "Agony_v2.1_De.lha", "Banshee_v3.3_AGA.lha"], result.Selected.Select(a => a.FileName));
    }

    [Fact]
    public void Select_orders_groups_by_title()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("Zool_v1.0.lha"),
                Archive("Agony_v2.1.lha"),
                Archive("Banshee_v3.3.lha"),
            ],
            NoPriorities());

        Assert.Equal(["agony", "banshee", "zool"], result.Groups.Select(group => group.Key));
        Assert.Equal(["Agony_v2.1.lha", "Banshee_v3.3.lha", "Zool_v1.0.lha"], result.Selected.Select(a => a.FileName));
    }

    [Fact]
    public void Select_treats_a_plus_title_as_its_own_game()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("IK_v1.0.lha"),
                Archive("IK+_v1.8_2063.lha"),
            ],
            NoPriorities());

        Assert.Equal(2, result.Groups.Count);
        Assert.Equal(2, result.Selected.Count);
    }

    [Fact]
    public void Select_breaks_a_full_tie_by_file_name()
    {
        WHDLoadArchive left = Archive("Agony_v1.0_AGA.lha");
        WHDLoadArchive right = Archive("Agony_v1.0_CD32.lha");
        SelectionCriteria criteria = NoPriorities();

        Assert.True(ArchiveSelector.Compare(left, right, criteria) < 0);
        Assert.True(ArchiveSelector.Compare(right, left, criteria) > 0);
        Assert.Equal(0, ArchiveSelector.Compare(left, left, criteria));
    }

    [Fact]
    public void Select_reports_the_group_and_archive_counts()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("Agony_v2.1.lha"),
                Archive("Agony_v2.1_De.lha"),
                Archive("Banshee_v3.3.lha"),
            ],
            NoPriorities());

        Assert.Equal(2, result.GroupCount);
        Assert.Equal(3, result.ArchiveCount);
        Assert.Equal(2, result.Selected.Count);
    }

    [Fact]
    public void Select_drops_a_game_that_only_has_a_non_english_release()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("Agony_v2.1_De.lha"),
                Archive("Banshee_v3.3.lha"),
            ],
            NoPriorities());

        Assert.Equal("Banshee_v3.3.lha", Assert.Single(result.Selected).FileName);
    }

    [Fact]
    public void Select_keeps_a_non_english_release_when_the_filter_is_off()
    {
        SelectionResult result = ArchiveSelector.Select(
            [Archive("Agony_v2.1_De.lha")],
            NoPriorities() with { ExcludeNonEnglish = false });

        Assert.Equal("Agony_v2.1_De.lha", Assert.Single(result.Selected).FileName);
    }

    [Fact]
    public void Select_treats_a_multi_language_release_as_english()
    {
        SelectionResult result = ArchiveSelector.Select(
            [
                Archive("Agony_v2.1_De.lha"),
                Archive("Agony_v2.1_DeEn.lha"),
            ],
            NoPriorities());

        Assert.Equal("Agony_v2.1_DeEn.lha", Assert.Single(result.Selected).FileName);
    }

    [Fact]
    public void IsFilteredOut_treats_an_archive_without_language_data_as_english()
    {
        WHDLoadArchive archive = new()
        {
            FileName = "Agony_v2.1.lha",
            Title = "Agony",
            GroupKey = "agony",
            Version = "2.1",
            ParsedVersion = ParsedVersion.Parse("2.1"),
            Tags = [],
            Ids = [],
            CategoryValues = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase),
        };

        Assert.False(ArchiveSelector.IsFilteredOut(archive, NoPriorities()));
    }

    [Fact]
    public void Select_rejects_null_arguments()
    {
        Assert.Throws<ArgumentNullException>(() => ArchiveSelector.Select(null!, NoPriorities()));
        Assert.Throws<ArgumentNullException>(() => ArchiveSelector.Select([], null!));
    }

    private static WHDLoadArchive Archive(string fileName) =>
        WhdLoadFileNameParser.TryCreateArchive(fileName)
        ?? throw new InvalidOperationException($"Could not parse '{fileName}'.");

    private static SelectionCriteria NoPriorities() => Priorities();

    private static SelectionCriteria Priorities(params (string Key, string[] Values)[] priorities)
    {
        Dictionary<string, IReadOnlyList<string>> map = new(StringComparer.OrdinalIgnoreCase);
        foreach ((string key, string[] values) in priorities)
        {
            map[key] = values;
        }

        return new SelectionCriteria { Priorities = map };
    }
}
