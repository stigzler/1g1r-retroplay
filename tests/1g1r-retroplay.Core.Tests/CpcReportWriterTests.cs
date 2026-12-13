using _1g1r_retroplay.Core.GamebaseCPC.Models;
using _1g1r_retroplay.Core.GamebaseCPC.Output;
using _1g1r_retroplay.Core.GamebaseCPC.Selection;

namespace _1g1r_retroplay.Core.Tests;

public sealed class CpcReportWriterTests
{
    [Fact]
    public void BuildContent_summarises_what_the_run_produced()
    {
        CpcGameSet single = CpcFixtures.Set("Alpha (E)", "A\\Alpha (E).dsk");
        CpcGameSet multi = CpcFixtures.Set("All-Stars (E)", "A\\All-Stars (E) - Disk 1A.dsk", "A\\All-Stars (E) - Disk 1B.dsk");

        CpcOutputResult result = CpcFixtures.Result(
            CpcOutputLayout.RomM,
            [
                CpcFixtures.OutputSet(single, @"C:\Output"),
                CpcFixtures.OutputSet(multi, @"C:\Output\All-Stars (E)", @"C:\Output\All-Stars (E)\All-Stars (E).m3u"),
            ],
            [
                CpcFixtures.OutputFile(single, @"C:\Output\Alpha (E).dsk", CpcWriteOutcome.Written),
                CpcFixtures.OutputFile(multi, @"C:\Output\All-Stars (E)\All-Stars (E) - Disk 1A.dsk", CpcWriteOutcome.Written),
                CpcFixtures.OutputFile(multi, @"C:\Output\All-Stars (E)\All-Stars (E) - Disk 1B.dsk", CpcWriteOutcome.AlreadyPresent),
            ]);

        string content = CpcReportWriter.BuildContent(result, new DateTimeOffset(2024, 5, 6, 7, 8, 0, TimeSpan.Zero));

        Assert.Contains("Romset standard: GameBase CPC (Amstrad CPC)", content, StringComparison.Ordinal);
        Assert.Contains("2024-05-06 07:08", content, StringComparison.Ordinal);
        Assert.Contains("Games written: 2", content, StringComparison.Ordinal);
        Assert.Contains("Files copied: 3", content, StringComparison.Ordinal);
        Assert.Contains("Single-file games: 1", content, StringComparison.Ordinal);
        Assert.Contains("Multi-file games: 1", content, StringComparison.Ordinal);
        Assert.Contains("Playlists written: 1", content, StringComparison.Ordinal);
        Assert.Contains("Already present: 1", content, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_lists_every_single_file_game_it_wrote()
    {
        CpcGameSet alpha = CpcFixtures.Set("Alpha (E)", "A\\Alpha (E).dsk");
        CpcGameSet beta = CpcFixtures.Set("Beta (E)", "B\\Beta (E).cdt");
        CpcGameSet multi = CpcFixtures.Set("All-Stars (E)", "A\\All-Stars (E) - Disk 1A.dsk", "A\\All-Stars (E) - Disk 1B.dsk");

        CpcOutputResult result = CpcFixtures.Result(
            CpcOutputLayout.RomM,
            [
                CpcFixtures.OutputSet(alpha, @"C:\Output"),
                CpcFixtures.OutputSet(beta, @"C:\Output"),
                CpcFixtures.OutputSet(multi, @"C:\Output\All-Stars (E)", @"C:\Output\All-Stars (E)\All-Stars (E).m3u"),
            ],
            []);

        string content = CpcReportWriter.BuildContent(result);

        Assert.Contains("SINGLE-FILE GAMES\r\n=================", content, StringComparison.Ordinal);
        Assert.Contains("Alpha (E)  Alpha (E).dsk", content, StringComparison.Ordinal);
        Assert.Contains("Beta (E)  Beta (E).cdt", content, StringComparison.Ordinal);

        // The multi-file game belongs to its own section, not this one.
        Assert.DoesNotContain("All-Stars (E)  All-Stars (E) - Disk 1A.dsk", content, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_lists_a_multi_file_game_and_every_part_it_needed()
    {
        CpcGameSet multi = CpcFixtures.Set("All-Stars (E)", "A\\All-Stars (E) - Disk 1A.dsk", "A\\All-Stars (E) - Disk 1B.dsk");
        CpcOutputResult result = CpcFixtures.Result(
            CpcOutputLayout.RomM,
            [CpcFixtures.OutputSet(multi, @"C:\Output\All-Stars (E)", @"C:\Output\All-Stars (E)\All-Stars (E).m3u")],
            [CpcFixtures.OutputFile(multi, @"C:\Output\All-Stars (E)\All-Stars (E) - Disk 1A.dsk", CpcWriteOutcome.Written)]);

        string content = CpcReportWriter.BuildContent(result);

        Assert.Contains("MULTI-MEDIA GAMES", content, StringComparison.Ordinal);
        Assert.Contains("All-Stars (E)  (2 files, Disk)", content, StringComparison.Ordinal);
        Assert.Contains("playlist: All-Stars (E).m3u", content, StringComparison.Ordinal);
        Assert.Contains("  All-Stars (E) - Disk 1B.dsk", content, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_names_a_failure_and_its_error()
    {
        CpcGameSet set = CpcFixtures.Set("Alpha (E)", "A\\Alpha (E).dsk");
        CpcOutputResult result = CpcFixtures.Result(
            CpcOutputLayout.RomM,
            [CpcFixtures.OutputSet(set, @"C:\Output")],
            [CpcFixtures.OutputFile(set, @"C:\Output\Alpha (E).dsk", CpcWriteOutcome.Failed, "disk full")]);

        string content = CpcReportWriter.BuildContent(result);

        Assert.Contains("FAILED", content, StringComparison.Ordinal);
        Assert.Contains("Alpha (E)  Alpha (E).dsk: disk full", content, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_groups_the_rows_that_produced_nothing_by_reason()
    {
        CpcGameSet set = CpcFixtures.Set("Alpha (E)", "A\\Alpha (E).dsk");
        CpcOutputResult result = CpcFixtures.Result(
            CpcOutputLayout.RomM,
            [CpcFixtures.OutputSet(set, @"C:\Output")],
            [CpcFixtures.OutputFile(set, @"C:\Output\Alpha (E).dsk", CpcWriteOutcome.Written)],
            [
                new CpcSkippedGame(CpcFixtures.Game("Gone One (E)", "G\\Gone One (E).dsk"), "Not on disk: G\\Gone One (E).dsk"),
                new CpcSkippedGame(CpcFixtures.Game("Gone Two (E)", "G\\Gone Two (E).dsk"), "Not on disk: G\\Gone Two (E).dsk"),
                new CpcSkippedGame(CpcFixtures.Game("Adult (E)", "A\\Adult (E).dsk"), "Adult title."),
            ]);

        string content = CpcReportWriter.BuildContent(result);

        Assert.Contains("ROWS THAT PRODUCED NOTHING", content, StringComparison.Ordinal);
        Assert.Contains("The database names a file that is not in the collection (2)", content, StringComparison.Ordinal);
        Assert.Contains("  Gone One (E)", content, StringComparison.Ordinal);
        Assert.Contains("Adult title. (1)", content, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_collapses_the_shared_file_reason_into_one_heading()
    {
        // The reason carries the file name, which differs per row, so it has to be generalised or every row
        // would get a heading of its own.
        CpcGameSet set = CpcFixtures.Set("Alpha (E)", "A\\Alpha (E).dsk");
        CpcOutputResult result = CpcFixtures.Result(
            CpcOutputLayout.RomM,
            [CpcFixtures.OutputSet(set, @"C:\Output")],
            [CpcFixtures.OutputFile(set, @"C:\Output\Alpha (E).dsk", CpcWriteOutcome.Written)],
            [
                new CpcSkippedGame(
                    CpcFixtures.Game("Alpha - Expansion (E)", "A\\Alpha (E).dsk"),
                    "The database points this game at A\\Alpha (E).dsk, which another row already provides."),
                new CpcSkippedGame(
                    CpcFixtures.Game("Beta - Expansion (E)", "B\\Beta (E).dsk"),
                    "The database points this game at B\\Beta (E).dsk, which another row already provides."),
            ]);

        string content = CpcReportWriter.BuildContent(result);

        Assert.Contains("The database points this game at a file another row already provides (2)", content, StringComparison.Ordinal);
        Assert.Contains("  Alpha - Expansion (E)", content, StringComparison.Ordinal);
        Assert.Contains("  Beta - Expansion (E)", content, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(CpcOutputLayout.RomM, "RomM layout")]
    [InlineData(CpcOutputLayout.GameBase, "GameBase layout")]
    [InlineData(CpcOutputLayout.Flatten, "Flattened layout")]
    public void BuildContent_explains_the_layout_it_used(CpcOutputLayout layout, string expected)
    {
        string content = CpcReportWriter.BuildContent(CpcFixtures.Result(layout, [], []));

        Assert.Contains(expected, content, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_mentions_the_playlists_only_when_one_was_written()
    {
        CpcGameSet multi = CpcFixtures.Set("All-Stars (E)", "A\\All-Stars (E) - Disk 1A.dsk", "A\\All-Stars (E) - Disk 1B.dsk");
        CpcGameSet single = CpcFixtures.Set("Alpha (E)", "A\\Alpha (E).dsk");

        string withPlaylist = CpcReportWriter.BuildContent(CpcFixtures.Result(
            CpcOutputLayout.RomM,
            [CpcFixtures.OutputSet(multi, @"C:\Output\All-Stars (E)", @"C:\Output\All-Stars (E)\All-Stars (E).m3u")],
            []));

        string withoutPlaylist = CpcReportWriter.BuildContent(CpcFixtures.Result(
            CpcOutputLayout.RomM,
            [CpcFixtures.OutputSet(single, @"C:\Output")],
            []));

        Assert.Contains(".m3u playlists", withPlaylist, StringComparison.Ordinal);
        Assert.DoesNotContain(".m3u playlists", withoutPlaylist, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_notes_that_some_destinations_were_renamed()
    {
        CpcGameSet set = CpcFixtures.Set("Alpha (E)", "A\\Alpha (E).dsk");
        CpcOutputResult result = CpcFixtures.Result(
            CpcOutputLayout.Flatten,
            [CpcFixtures.OutputSet(set, @"C:\Output", renamed: true)],
            []);

        Assert.Contains("(2), (3)...", CpcReportWriter.BuildContent(result), StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_stays_readable_when_nothing_was_skipped_or_failed()
    {
        string content = CpcReportWriter.BuildContent(CpcFixtures.Result(CpcOutputLayout.RomM, [], []));

        // The section index always lists the names, so look for the underlined headings instead.
        Assert.DoesNotContain("FAILED\r\n======", content, StringComparison.Ordinal);
        Assert.DoesNotContain("MULTI-MEDIA GAMES\r\n=================", content, StringComparison.Ordinal);
        Assert.DoesNotContain("SINGLE-FILE GAMES\r\n=================", content, StringComparison.Ordinal);
        Assert.DoesNotContain("ROWS THAT PRODUCED NOTHING\r\n==========================", content, StringComparison.Ordinal);
        Assert.Contains("Rows that produced nothing: 0", content, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_is_plain_text_and_never_markdown()
    {
        CpcGameSet multi = CpcFixtures.Set("All-Stars (E)", "A\\All-Stars (E) - Disk 1A.dsk", "A\\All-Stars (E) - Disk 1B.dsk");
        CpcOutputResult result = CpcFixtures.Result(
            CpcOutputLayout.RomM,
            [
                CpcFixtures.OutputSet(multi, @"C:\Output\All-Stars (E)", @"C:\Output\All-Stars (E)\All-Stars (E).m3u"),
            ],
            [CpcFixtures.OutputFile(multi, @"C:\Output\All-Stars (E)\All-Stars (E) - Disk 1A.dsk", CpcWriteOutcome.Failed, "disk full")],
            [new CpcSkippedGame(CpcFixtures.Game("Gone One (E)", "G\\Gone One (E).dsk"), "Adult title.")]);

        string content = CpcReportWriter.BuildContent(result);

        Assert.DoesNotContain("**", content, StringComparison.Ordinal);
        Assert.DoesNotContain("## ", content, StringComparison.Ordinal);
        Assert.DoesNotContain("`", content, StringComparison.Ordinal);
        Assert.DoesNotContain("| ", content, StringComparison.Ordinal);
    }
}
