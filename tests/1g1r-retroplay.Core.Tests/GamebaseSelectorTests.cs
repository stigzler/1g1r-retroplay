using _1g1r_retroplay.Core.GamebaseST.Models;
using _1g1r_retroplay.Core.GamebaseST.Parsing;
using _1g1r_retroplay.Core.GamebaseST.Selection;
using _1g1r_retroplay.Core.GamebaseST.Tags;
using _1g1r_retroplay.Core.WHDLoad.Selection;

namespace _1g1r_retroplay.Core.Tests;

public sealed class GamebaseSelectorTests
{
    [Fact]
    public void BuildGroups_merges_an_original_and_a_plain_copy()
    {
        AssertSingleGroup("Alpha Waves (Original).zip", "Alpha Waves.zip");
    }

    [Fact]
    public void BuildGroups_merges_a_crack_and_a_verified_dump()
    {
        AssertSingleGroup(
            "Checkmate (1987)(Diamond)[cr Automation].zip",
            "Checkmate (1987)(Diamond)[!].zip");
    }

    [Fact]
    public void BuildGroups_merges_two_copies_from_different_compilations()
    {
        AssertSingleGroup(
            "Goldrunner (Pasti Original).zip",
            "Goldrunner (Hit Disks Volume 1)(Pasti Original).zip");
    }

    [Fact]
    public void BuildGroups_merges_a_dated_and_an_undated_copy()
    {
        AssertSingleGroup(
            "Carrier Command (Pasti Original).zip",
            "Carrier Command (1988)(Rainbird)(M3)[!].zip");
    }

    [Fact]
    public void BuildGroups_merges_copies_with_different_publishers()
    {
        AssertSingleGroup(
            "Archipelagos (1989)(Logotron)[cr Vapour].zip",
            "Archipelagos (1989)(Fanfare)(US)[!].zip");
    }

    [Fact]
    public void BuildGroups_merges_a_budget_rerelease_and_a_full_price_release()
    {
        AssertSingleGroup(
            "Turrican II (1991)(Kixx)[!].zip",
            "Turrican II (1991)(Rainbow Arts)[cr Replicants][t].zip");
    }

    [Fact]
    public void BuildGroups_merges_the_dungeon_master_version_and_language_variants()
    {
        AssertSingleGroup(
            "Dungeon Master (v1.0).zip",
            "Dungeon Master (v1.1).zip",
            "Dungeon Master (v1.2)(De).zip",
            "Dungeon Master (v1.3)(Fr).zip");
    }

    [Fact]
    public void BuildGroups_merges_the_time_bandit_pre_release_variants_and_versions()
    {
        AssertSingleGroup(
            "Time Bandit (v.96 variant 1).zip",
            "Time Bandit (v.96 variant 2).zip",
            "Time Bandit (v2.0).zip",
            "Time Bandit (v2.1).zip");
    }

    [Fact]
    public void Select_prefers_the_latest_version_over_an_earlier_pre_release()
    {
        GamebaseSelectionResult result = Select(
            Entry("Time Bandit (v.96 variant 1).zip"),
            Entry("Time Bandit (v.96 variant 2).zip"),
            Entry("Time Bandit (v2.0).zip"),
            Entry("Time Bandit (v2.1).zip"));

        Assert.Equal("Time Bandit (v2.1).zip", result.Selected[0].FileName);
    }

    [Fact]
    public void BuildGroups_keeps_the_fun_school_age_ranges_apart()
    {
        AssertSeparateGroups(
            "Fun School 2 (6 to 8s).zip",
            "Fun School 2 (Over 8s).zip",
            "Fun School 2 (Under 6s).zip");
    }

    [Fact]
    public void BuildGroups_keeps_a_plus_title_apart_from_the_base_title()
    {
        AssertSeparateGroups("International Karate.zip", "International Karate +.zip");
        AssertSeparateGroups("Battletris.zip", "Battletris+.zip");
    }

    [Fact]
    public void BuildGroups_keeps_two_unrelated_games_that_share_a_title_apart()
    {
        AssertSeparateGroups(
            "Hunt for Red October, The (1987)(Argus Press)[cr Automation].zip",
            "Hunt for Red October, The (1990)(Grandslam)[cr Replicants][t].zip");
    }

    [Fact]
    public void BuildGroups_keeps_a_demo_apart_from_the_retail_release()
    {
        AssertSeparateGroups(
            "Archipelagos (demo)(1989)(Logotron).zip",
            "Archipelagos (1989)(Fanfare)(US)[!].zip");
    }

    [Fact]
    public void BuildGroups_keeps_add_on_disks_apart_from_the_base_game()
    {
        AssertSeparateGroups(
            "Sim City v1.0 (1989)(Maxis)[!].zip",
            "Sim City - Terrain Editor.zip",
            "Sim City - Extra Levels.zip");

        AssertSeparateGroups(
            "Dungeon Master.zip",
            "Dungeon Master Datadisk 1 - Kids Dungeon.zip",
            "Dungeon Master 2 - Legend of Skulldeep.zip");
    }

    [Fact]
    public void BuildGroups_keeps_numbered_sequels_and_scenery_disks_apart()
    {
        AssertSeparateGroups(
            "Goldrunner.zip",
            "Goldrunner II.zip",
            "Goldrunner II - Scenery Disk 1.zip",
            "Goldrunner II - Scenery Disk 2.zip");

        AssertSeparateGroups("Sentry, The.zip", "Sentry, The1.zip");
    }

    [Fact]
    public void BuildGroups_merges_an_unknown_year_placeholder_with_a_real_year()
    {
        AssertSingleGroup("Some Game (19xx)(Ocean).zip", "Some Game (1990)(Ocean).zip");
    }

    [Fact]
    public void BuildGroups_ignores_a_trailing_article()
    {
        AssertSingleGroup(
            "3D Construction Kit, The (v1.10)(Pasti Original).zip",
            "3D Construction Kit.zip");
    }

    [Fact]
    public void BuildGroups_keeps_publisher_variants_apart_when_the_user_opts_in()
    {
        GamebaseSelectionCriteria criteria = GamebaseSelectionCriteria.Default with { TreatPublisherAsIdentity = true };

        List<GamebaseGroup> groups = GamebaseSelector.BuildGroups(
            [
                Entry("Legend (CRL).zip"),
                Entry("Legend.zip"),
            ],
            criteria);

        Assert.Equal(2, groups.Count);
    }

    [Fact]
    public void Select_prefers_a_crack_over_a_verified_dump()
    {
        GamebaseSelectionResult result = Select(
            Entry("Checkmate (1987)(Diamond)[!].zip"),
            Entry("Checkmate (1987)(Diamond)[cr Automation].zip"));

        Assert.Equal("Checkmate (1987)(Diamond)[cr Automation].zip", result.Selected[0].FileName);
    }

    [Fact]
    public void Select_prefers_a_plain_floppy_over_a_protected_original()
    {
        GamebaseSelectionResult result = Select(
            Entry("Goldrunner (Pasti Original).zip", GamebaseTier.Stx),
            Entry("Goldrunner.zip", GamebaseTier.Standard));

        Assert.Equal(GamebaseTier.Standard, result.Selected[0].Tier);
    }

    [Fact]
    public void Select_prefers_a_single_image_build_over_a_multi_disk_build()
    {
        GamebaseSelectionResult result = Select(
            Entry("Alpha Waves (1989)(Ocean)[3 Disks][!].zip", disks: 3),
            Entry("Alpha Waves (1989)(Ocean)[cr Automation].zip", disks: 1));

        Assert.Equal(1, result.Selected[0].DiskCount);
    }

    [Fact]
    public void Select_drops_a_demo_when_demos_are_excluded()
    {
        GamebaseSelectionResult result = Select(
            Entry("Archipelagos (demo)(1989)(Logotron).zip"),
            Entry("Archipelagos (1989)(Fanfare)(US)[!].zip"));

        Assert.Equal("Archipelagos (1989)(Fanfare)(US)[!].zip", result.Selected[0].FileName);
        Assert.Contains(result.Excluded, entry => entry.IsDemoOrPreview);
    }

    [Fact]
    public void Select_drops_a_non_english_release_when_english_is_required()
    {
        GamebaseSelectionResult result = Select(
            Entry("Alpha Waves (1989)(Ocean)(Fr)[!].zip"),
            Entry("Alpha Waves (1989)(Ocean)(En)[!].zip"));

        Assert.Equal("Alpha Waves (1989)(Ocean)(En)[!].zip", result.Selected[0].FileName);
        Assert.Single(result.Excluded);
    }

    [Fact]
    public void Select_keeps_a_multi_language_release_when_english_is_required()
    {
        GamebaseSelectionResult result = Select(Entry("Carrier Command (1988)(Rainbird)(M3)[!].zip"));

        Assert.Single(result.Selected);
        Assert.Empty(result.Excluded);
    }

    [Fact]
    public void GetExclusionReason_reports_why_an_archive_was_dropped()
    {
        Assert.Equal(
            ExclusionReason.DemoOrPreview,
            GamebaseSelector.GetExclusionReason(
                Entry("Archipelagos (demo)(1989)(Logotron).zip"),
                GamebaseSelectionCriteria.Default));

        Assert.Equal(
            ExclusionReason.NonEnglish,
            GamebaseSelector.GetExclusionReason(
                Entry("Alpha Waves (1989)(Ocean)(De)[!].zip"),
                GamebaseSelectionCriteria.Default));
    }

    [Fact]
    public void ExplainPreference_names_the_category_that_decided_it()
    {
        GamebaseEntry crack = Entry("Checkmate (1987)(Diamond)[cr Automation].zip");
        GamebaseEntry verified = Entry("Checkmate (1987)(Diamond)[!].zip");

        string explanation = GamebaseSelector.ExplainPreference(crack, verified, GamebaseSelectionCriteria.Default);

        Assert.Contains("Release quality", explanation);
        Assert.Contains("Cracked", explanation);
    }

    [Fact]
    public void Group_reports_a_review_when_it_contains_an_unrecognised_tag()
    {
        List<GamebaseGroup> groups = GamebaseSelector.BuildGroups(
            [Entry("Alpha Waves (Frobnicated).zip"), Entry("Alpha Waves.zip")],
            GamebaseSelectionCriteria.Default);

        Assert.Equal(2, groups.Count);
        Assert.Contains(groups, group => group.NeedsReview);
    }

    private static void AssertSingleGroup(params string[] fileNames)
    {
        List<GamebaseGroup> groups = GamebaseSelector.BuildGroups(
            [.. fileNames.Select(fileName => Entry(fileName))],
            GamebaseSelectionCriteria.Default);

        Assert.Single(groups);
        Assert.Equal(fileNames.Length, groups[0].Entries.Count);
    }

    private static void AssertSeparateGroups(params string[] fileNames)
    {
        List<GamebaseGroup> groups = GamebaseSelector.BuildGroups(
            [.. fileNames.Select(fileName => Entry(fileName))],
            GamebaseSelectionCriteria.Default);

        Assert.Equal(fileNames.Length, groups.Count);
    }

    private static GamebaseSelectionResult Select(params GamebaseEntry[] entries) =>
        GamebaseSelector.Select(entries, GamebaseSelectionCriteria.Default);

    internal static GamebaseEntry Entry(
        string fileName,
        string tier = GamebaseTier.Standard,
        int disks = 1)
    {
        Assert.True(GamebaseFileNameParser.TryParse(fileName, out GamebaseFileNameParts? parts));
        Assert.NotNull(parts);

        return new GamebaseEntry(parts, $@"C:\GamebaseST\{tier}\{fileName}", tier, disks, 4096);
    }
}
