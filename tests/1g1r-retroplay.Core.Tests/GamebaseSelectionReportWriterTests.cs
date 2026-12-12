using _1g1r_retroplay.Core.GamebaseST.Models;
using _1g1r_retroplay.Core.GamebaseST.Selection;
using _1g1r_retroplay.Core.GamebaseST.Tags;

namespace _1g1r_retroplay.Core.Tests;

public sealed class GamebaseSelectionReportWriterTests
{
    [Fact]
    public void BuildContent_lists_the_kept_archive_and_the_reason_the_other_lost()
    {
        GamebaseSelectionResult result = Select(
            GamebaseSelectorTests.Entry("Checkmate (1987)(Diamond)[!].zip"),
            GamebaseSelectorTests.Entry("Checkmate (1987)(Diamond)[cr Automation].zip"));

        string report = GamebaseSelectionReportWriter.BuildContent(result, GamebaseSelectionCriteria.Default);

        Assert.Contains("+ Checkmate (1987)(Diamond)[cr Automation].zip", report, StringComparison.Ordinal);
        Assert.Contains("  - Checkmate (1987)(Diamond)[!].zip", report, StringComparison.Ordinal);
        Assert.Contains("[Release quality:", report, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_reports_an_unrecognised_tag_in_the_needs_review_section()
    {
        GamebaseSelectionResult result = Select(
            GamebaseSelectorTests.Entry("Alpha Waves (Frobnicated).zip"),
            GamebaseSelectorTests.Entry("Alpha Waves.zip"));

        string report = GamebaseSelectionReportWriter.BuildContent(result, GamebaseSelectionCriteria.Default);

        int reviewIndex = SectionIndex(report, "NEEDS REVIEW");
        int multiIndex = SectionIndex(report, "GAMES WITH MORE THAN ONE RELEASE");

        Assert.True(reviewIndex >= 0, "The report should have a NEEDS REVIEW section.");
        Assert.True(reviewIndex < multiIndex, "NEEDS REVIEW should come before the release sections.");
        Assert.Contains("Frobnicated", report, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_says_none_when_nothing_needs_review()
    {
        GamebaseSelectionResult result = Select(
            GamebaseSelectorTests.Entry("Checkmate (1987)(Diamond)[!].zip"),
            GamebaseSelectorTests.Entry("Checkmate (1987)(Diamond)[cr Automation].zip"));

        string report = GamebaseSelectionReportWriter.BuildContent(result, GamebaseSelectionCriteria.Default);

        int reviewIndex = SectionIndex(report, "NEEDS REVIEW");
        int nextIndex = SectionIndex(report, "GAMES WITH MORE THAN ONE RELEASE");

        Assert.DoesNotContain("Frobnicated", report, StringComparison.Ordinal);
        Assert.Contains("(none)", report[reviewIndex..nextIndex], StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_lists_excluded_demos_separately()
    {
        GamebaseSelectionResult result = Select(
            GamebaseSelectorTests.Entry("Archipelagos (demo)(1989)(Logotron).zip"),
            GamebaseSelectorTests.Entry("Archipelagos (1989)(Fanfare)(US)[!].zip"));

        string report = GamebaseSelectionReportWriter.BuildContent(result, GamebaseSelectionCriteria.Default);

        int demoIndex = SectionIndex(report, "EXCLUDED DEMOS AND PREVIEWS");
        int tierIndex = SectionIndex(report, "OUTPUT BY TIER");

        Assert.True(demoIndex >= 0 && demoIndex < tierIndex);
        Assert.Contains("- Archipelagos (demo)(1989)(Logotron).zip", report, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_reports_a_game_whose_only_release_was_excluded()
    {
        GamebaseSelectionResult result = Select(
            GamebaseSelectorTests.Entry("Alpha Waves (demo)(1989)(Ocean).zip"));

        string report = GamebaseSelectionReportWriter.BuildContent(result, GamebaseSelectionCriteria.Default);

        int index = SectionIndex(report, "GAMES WITH NO ELIGIBLE RELEASE");
        Assert.Contains("- Alpha Waves (1 release: demo)", report[index..], StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_echoes_the_criteria_it_ran_with()
    {
        GamebaseSelectionCriteria criteria = GamebaseSelectionCriteria.Default with
        {
            TreatPublisherAsIdentity = true,
            PreferFewerDisks = false,
        };

        string report = GamebaseSelectionReportWriter.BuildContent(
            Select(GamebaseSelectorTests.Entry("Alpha Waves.zip")),
            criteria);

        Assert.Contains("Treat publisher as part of the game identity: True", report, StringComparison.Ordinal);
        Assert.Contains("Prefer fewer disks on a tie: False", report, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_prints_the_ordered_priorities()
    {
        string report = GamebaseSelectionReportWriter.BuildContent(
            Select(GamebaseSelectorTests.Entry("Alpha Waves.zip")),
            GamebaseSelectionCriteria.Default);

        Assert.Contains("Release quality: Cracked > Plain > Verified > Original > Alt > Bad", report, StringComparison.Ordinal);
        Assert.Contains("Tier: ST > STX > HD", report, StringComparison.Ordinal);
        Assert.Contains("Crack group: Replicants > Automation", report, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_counts_the_output_by_tier()
    {
        GamebaseSelectionResult result = Select(
            GamebaseSelectorTests.Entry("Alpha Waves.zip"),
            GamebaseSelectorTests.Entry("Goldrunner (Pasti Original).zip", GamebaseTier.Stx),
            GamebaseSelectorTests.Entry("Turrican II.zip", GamebaseTier.HardDisk));

        string report = GamebaseSelectionReportWriter.BuildContent(result, GamebaseSelectionCriteria.Default);
        string tierSection = report[SectionIndex(report, "OUTPUT BY TIER")..];

        Assert.Contains("ST: 1", tierSection, StringComparison.Ordinal);
        Assert.Contains("STX: 1", tierSection, StringComparison.Ordinal);
        Assert.Contains("HD: 1", tierSection, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_lists_hard_disk_installs_that_need_manual_setup()
    {
        GamebaseSelectionResult result = Select(
            GamebaseSelectorTests.Entry("Alpha Waves.zip"),
            GamebaseSelectorTests.Entry("Turrican II (HD).zip", GamebaseTier.HardDisk));

        string report = GamebaseSelectionReportWriter.BuildContent(result, GamebaseSelectionCriteria.Default);
        string section = report[SectionIndex(report, "HARD-DISK INSTALLS")..SectionIndex(report, "OUTPUT BY TIER")];

        Assert.Contains("- Turrican II (HD).zip", section, StringComparison.Ordinal);
        Assert.DoesNotContain("Alpha Waves.zip", section, StringComparison.Ordinal);
        Assert.Contains("RetroArch", section, StringComparison.Ordinal);

        // The archives are the master copy, so the report must not imply they were rewritten.
        Assert.Contains("unmodified", section, StringComparison.Ordinal);
        Assert.Contains("Hatari", section, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_records_the_source_folder_and_the_romset_standard()
    {
        string report = GamebaseSelectionReportWriter.BuildContent(
            Select(GamebaseSelectorTests.Entry("Alpha Waves.zip")),
            GamebaseSelectionCriteria.Default,
            @"C:\GamebaseST\Games",
            new DateTimeOffset(2024, 5, 1, 13, 45, 0, TimeSpan.Zero));

        Assert.Contains("Romset standard: GamebaseST (Atari ST)", report, StringComparison.Ordinal);
        Assert.Contains(@"Source folder: C:\GamebaseST\Games", report, StringComparison.Ordinal);
        Assert.Contains("2024-05-01 13:45", report, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_uses_windows_line_endings()
    {
        string report = GamebaseSelectionReportWriter.BuildContent(
            Select(GamebaseSelectorTests.Entry("Alpha Waves.zip")),
            GamebaseSelectionCriteria.Default);

        Assert.Contains("\r\n", report, StringComparison.Ordinal);
        Assert.DoesNotContain("\n", report.Replace("\r\n", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
    }

    private static GamebaseSelectionResult Select(params GamebaseEntry[] entries) =>
        GamebaseSelector.Select(entries, GamebaseSelectionCriteria.Default);

    /// <summary>
    /// Finds the heading rather than the index entry, because every section name also appears in the
    /// SECTIONS list near the top of the report.
    /// </summary>
    private static int SectionIndex(string report, string title)
    {
        int index = report.IndexOf(title + "\r\n" + new string('=', title.Length), StringComparison.Ordinal);
        Assert.True(index >= 0, $"The report has no '{title}' section.");
        return index;
    }
}
