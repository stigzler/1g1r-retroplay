using System.Text;

using _1g1r_retroplay.Core.WHDLoad.Models;
using _1g1r_retroplay.Core.WHDLoad.Parsing;
using _1g1r_retroplay.Core.WHDLoad.Selection;
using _1g1r_retroplay.Core.WHDLoad.Tags;

namespace _1g1r_retroplay.Core.Tests;

public sealed class SelectionReportWriterTests
{
    [Fact]
    public void BuildContent_marks_the_winner_and_explains_the_loser()
    {
        string report = Report(
            [Archive("Agony_v1.5_AGA.lha"), Archive("Agony_v2.1_AGA.lha")],
            NoPriorities());

        Assert.Contains("+ Agony_v2.1_AGA.lha\r\n", report, StringComparison.Ordinal);
        Assert.Contains("  - Agony_v1.5_AGA.lha [Version: 2.1 beats 1.5]\r\n", report, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_explains_a_loss_on_a_priority_axis()
    {
        string report = Report(
            [Archive("Agony_v2.1.lha"), Archive("Agony_v2.1_De.lha")],
            Priorities((TagCategories.Language, ["En", "De"])) with { ExcludeNonEnglish = false });

        Assert.Contains("+ Agony_v2.1.lha\r\n", report, StringComparison.Ordinal);
        Assert.Contains("  - Agony_v2.1_De.lha [Language: En beats De]\r\n", report, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_explains_a_loss_to_a_missing_tag()
    {
        string report = Report(
            [Archive("Banshee_v3.3.lha"), Archive("Banshee_v3.3_AGA.lha")],
            Priorities((TagCategories.System, ["AGA"])));

        Assert.Contains("+ Banshee_v3.3_AGA.lha\r\n", report, StringComparison.Ordinal);
        Assert.Contains("  - Banshee_v3.3.lha [System: AGA beats ECS/OCS]\r\n", report, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_names_the_no_tag_entry_for_a_truly_untagged_loss()
    {
        string report = Report(
            [Archive("Agony_v2.1.lha"), Archive("Agony_v2.1_512k.lha")],
            Priorities((TagCategories.Memory, ["512k", TagCategories.NoTag])));

        Assert.Contains("+ Agony_v2.1_512k.lha\r\n", report, StringComparison.Ordinal);
        Assert.Contains("  - Agony_v2.1.lha [Memory: 512k beats (no tag)]\r\n", report, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_explains_a_loss_on_the_release_state()
    {
        string report = Report(
            [Archive("JimPower_v3.0-Beta.lha"), Archive("JimPower_v3.0.lha")],
            Priorities((TagCategories.Version, ["Release", "PreRelease"])));

        Assert.Contains("+ JimPower_v3.0.lha\r\n", report, StringComparison.Ordinal);
        Assert.Contains("  - JimPower_v3.0-Beta.lha [Version: release beats pre-release]\r\n", report, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_lists_excluded_demos_in_their_own_section()
    {
        string report = Report(
            [Archive("AgonyDemo_v1.0.lha"), Archive("Agony_v2.1.lha")],
            NoPriorities());

        Assert.Contains("- AgonyDemo_v1.0.lha", Section(report, "EXCLUDED DEMOS AND PREVIEWS"), StringComparison.Ordinal);
        Assert.DoesNotContain("AgonyDemo_v1.0.lha", Section(report, "GAMES WITH MORE THAN ONE RELEASE"), StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_lists_excluded_non_english_releases_in_their_own_section()
    {
        string report = Report(
            [Archive("Agony_v2.1_De.lha"), Archive("Agony_v2.1.lha")],
            NoPriorities());

        Assert.Contains("- Agony_v2.1_De.lha", Section(report, "EXCLUDED NON-ENGLISH RELEASES"), StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_names_games_that_lost_every_release()
    {
        string report = Report([Archive("Nuxelia_v1.0_De.lha")], NoPriorities());

        Assert.Contains("- Nuxelia (1 release: non-English)", Section(report, "GAMES WITH NO ELIGIBLE RELEASE"), StringComparison.Ordinal);
        Assert.DoesNotContain("+ Nuxelia_v1.0_De.lha", report, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_explains_every_cause_for_a_game_that_lost_all_releases()
    {
        string report = Report(
            [Archive("NuxeliaDemo_v1.0.lha"), Archive("Nuxelia_v1.0_De.lha"), Archive("Nuxelia_v1.1_Fr.lha")],
            NoPriorities());

        Assert.Contains(
            "- Nuxelia (3 releases: demo, 2 non-English)",
            Section(report, "GAMES WITH NO ELIGIBLE RELEASE"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_writes_none_for_sections_that_are_empty()
    {
        string report = Report([Archive("Agony_v2.1.lha")], NoPriorities());

        Assert.Contains("(none)", Section(report, "GAMES WITH MORE THAN ONE RELEASE"), StringComparison.Ordinal);
        Assert.Contains("(none)", Section(report, "EXCLUDED DEMOS AND PREVIEWS"), StringComparison.Ordinal);
        Assert.Contains("+ Agony_v2.1.lha", Section(report, "GAMES WITH A SINGLE RELEASE"), StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_keeps_every_archive_when_one_per_game_is_off()
    {
        string report = Report(
            [Archive("Agony_v1.5_AGA.lha"), Archive("Agony_v2.1_AGA.lha")],
            NoPriorities() with { OnePerGroup = false });

        string section = Section(report, "GAMES WITH MORE THAN ONE RELEASE");
        Assert.Contains("+ Agony_v1.5_AGA.lha", section, StringComparison.Ordinal);
        Assert.Contains("+ Agony_v2.1_AGA.lha", section, StringComparison.Ordinal);
        Assert.DoesNotContain("  - ", section, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_records_the_settings_and_the_source_dat()
    {
        string report = SelectionReportWriter.BuildContent(
            Select([Archive("Agony_v2.1_AGA.lha")], NoPriorities()),
            NoPriorities() with { ExcludeNonEnglish = false },
            @"C:\dats\Commodore Amiga.dat");

        Assert.Contains(@"Source DAT: C:\dats\Commodore Amiga.dat", report, StringComparison.Ordinal);
        Assert.Contains("Exclude non-English releases: False", report, StringComparison.Ordinal);
        Assert.Contains("Keep one archive per game: True", report, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_lists_the_active_priority_orders()
    {
        string report = Report(
            [Archive("Agony_v2.1_AGA.lha")],
            Priorities((TagCategories.System, ["AGA", "ECS/OCS"])));

        Assert.Contains("System: AGA > ECS/OCS", report, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_indexes_every_section()
    {
        string report = Report([Archive("Agony_v2.1.lha")], NoPriorities());

        foreach (string title in (string[])
                 [
                     "GAMES WITH MORE THAN ONE RELEASE",
                     "GAMES WITH A SINGLE RELEASE",
                     "EXCLUDED DEMOS AND PREVIEWS",
                     "EXCLUDED NON-ENGLISH RELEASES",
                     "GAMES WITH NO ELIGIBLE RELEASE",
                 ])
        {
            Assert.Contains("* " + title, report, StringComparison.Ordinal);
            Assert.Contains(title + "\r\n" + new string('=', title.Length) + "\r\n", report, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void BuildContent_uses_windows_line_endings()
    {
        string report = Report([Archive("Agony_v2.1.lha")], NoPriorities());

        Assert.Contains("\r\n", report, StringComparison.Ordinal);
        Assert.DoesNotContain("\n", report.Replace("\r\n", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_rejects_null_arguments()
    {
        SelectionResult result = Select([Archive("Agony_v2.1.lha")], NoPriorities());

        Assert.Throws<ArgumentNullException>(() => SelectionReportWriter.BuildContent(null!, NoPriorities()));
        Assert.Throws<ArgumentNullException>(() => SelectionReportWriter.BuildContent(result, null!));
    }

    [Fact]
    public void Write_saves_utf8_without_a_byte_order_mark()
    {
        string path = Path.Combine(Path.GetTempPath(), $"1g1r-{Guid.NewGuid():N} report.txt");
        try
        {
            SelectionReportWriter.Write(
                path,
                Select([Archive("Agony_v1.5_AGA.lha"), Archive("Agony_v2.1_AGA.lha")], NoPriorities()),
                NoPriorities());

            byte[] bytes = File.ReadAllBytes(path);
            Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "The file must not start with a UTF-8 BOM.");
            Assert.Contains("+ Agony_v2.1_AGA.lha", Encoding.UTF8.GetString(bytes), StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Write_rejects_a_blank_path()
    {
        SelectionResult result = Select([Archive("Agony_v2.1.lha")], NoPriorities());

        Assert.Throws<ArgumentException>(() => SelectionReportWriter.Write(" ", result, NoPriorities()));
    }

    private static string Report(IReadOnlyCollection<WHDLoadArchive> archives, SelectionCriteria criteria) =>
        SelectionReportWriter.BuildContent(Select(archives, criteria), criteria);

    private static SelectionResult Select(IReadOnlyCollection<WHDLoadArchive> archives, SelectionCriteria criteria) =>
        ArchiveSelector.Select(archives, criteria);

    private static string Section(string report, string title)
    {
        string heading = title + "\r\n" + new string('=', title.Length) + "\r\n";
        int start = report.IndexOf(heading, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Section '{title}' was not found.");
        int next = report.IndexOf("\r\n\r\n\r\n", start, StringComparison.Ordinal);
        return next < 0 ? report[start..] : report[start..next];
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
