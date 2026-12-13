using _1g1r_retroplay.Core.GamebaseCPC.Models;
using _1g1r_retroplay.Core.GamebaseCPC.Parsing;

namespace _1g1r_retroplay.Core.Tests;

public sealed class CpcFileNameParserTests
{
    [Theory]
    [InlineData("3D Grand Prix (E).dsk")]
    [InlineData("720° (E).cdt")]
    [InlineData("1000 Bornes (F) - Novtech.dsk")]
    public void TryParse_leaves_a_file_that_names_no_part_whole(string relativePath)
    {
        Assert.True(CpcFileNameParser.TryParse(relativePath, out CpcFileNameParts parts));

        Assert.Equal(CpcMediaFamily.None, parts.Family);
        Assert.False(parts.IsMultiPart);
        Assert.Equal(Path.GetFileNameWithoutExtension(relativePath), parts.BaseName);
        Assert.Empty(parts.PartLabel);
    }

    [Theory]
    [InlineData("3D Grand Prix (E) - Side A.cdt", "3D Grand Prix (E)", null, 'A', null)]
    [InlineData("All-Stars (E) - Disk 1A.dsk", "All-Stars (E)", 1, 'A', null)]
    [InlineData("All-Stars (E) - Disk 2B.dsk", "All-Stars (E)", 2, 'B', null)]
    [InlineData("All-Stars (E) - Side 1A.cdt", "All-Stars (E)", 1, 'A', null)]
    [InlineData("10 Jeux Spectaculaires (E) - Disk 1B.dsk", "10 Jeux Spectaculaires (E)", 1, 'B', null)]
    public void TryParse_splits_a_numbered_part_from_its_game(
        string relativePath,
        string expectedBase,
        int? expectedNumber,
        char? expectedSide,
        string? expectedQualifier)
    {
        Assert.True(CpcFileNameParser.TryParse(relativePath, out CpcFileNameParts parts));

        Assert.Equal(expectedBase, parts.BaseName);
        Assert.Equal(expectedNumber, parts.PartNumber);
        Assert.Equal(expectedSide, parts.PartSide);
        Assert.Equal(expectedQualifier, parts.Qualifier);
        Assert.Null(parts.Note);
    }

    [Theory]
    [InlineData("Zork I (E) - Boot Disk.dsk", "Boot Disk", 0)]
    [InlineData("Zork I (E) - Game Disk.dsk", "Game Disk", 1)]
    [InlineData("CP-M Plus (E) - CPM Boot Disk.dsk", "CPM Boot Disk", 0)]
    [InlineData("Sorcerer (E) - Program Disk.dsk", "Program Disk", 3)]
    public void TryParse_ranks_a_role_named_part_so_boot_disks_come_first(
        string relativePath,
        string expectedKeyword,
        int expectedRank)
    {
        Assert.True(CpcFileNameParser.TryParse(relativePath, out CpcFileNameParts parts));

        Assert.Equal(CpcMediaFamily.Role, parts.Family);
        Assert.Equal(expectedKeyword, parts.PartKeyword);
        Assert.Equal(expectedRank, parts.RoleRank);
    }

    [Fact]
    public void TryParse_matches_the_longest_role_keyword_before_its_suffix()
    {
        // "CPM Boot Disk" has to win over "Boot Disk", which would otherwise swallow it as a title prefix.
        Assert.True(CpcFileNameParser.TryParse("CP-M Plus (E) - CPM Boot Disk.dsk", out CpcFileNameParts parts));

        Assert.Equal("CP-M Plus (E)", parts.BaseName);
    }

    [Fact]
    public void TryParse_keeps_a_qualifier_out_of_the_game_name_so_the_parts_stay_together()
    {
        Assert.True(CpcFileNameParser.TryParse(
            "ADI Anglais 3eme (E,F) - Environnement - Disk 1A.dsk",
            out CpcFileNameParts first));
        Assert.True(CpcFileNameParser.TryParse(
            "ADI Anglais 3eme (E,F) - Application - Disk 2A.dsk",
            out CpcFileNameParts second));

        Assert.Equal("ADI Anglais 3eme (E,F)", first.BaseName);
        Assert.Equal("Environnement", first.Qualifier);
        Assert.Equal("Application", second.Qualifier);
        Assert.Equal(first.GroupKey, second.GroupKey);
    }

    [Fact]
    public void TryParse_keeps_a_parenthesised_segment_in_the_title_rather_than_treating_it_as_a_qualifier()
    {
        Assert.True(CpcFileNameParser.TryParse(
            "Teach Yourself Amstrad Basic - A Tutorial Guide - Part 2 (E) - Side A.cdt",
            out CpcFileNameParts parts));

        Assert.Equal("Teach Yourself Amstrad Basic - A Tutorial Guide - Part 2 (E)", parts.BaseName);
        Assert.Null(parts.Qualifier);
        Assert.Equal(CpcMediaFamily.Side, parts.Family);
    }

    [Fact]
    public void TryParse_does_not_treat_a_bare_game_as_a_part()
    {
        // "Game Over II" is a title, so the only part token here is the "Side 1A" at the end.
        Assert.True(CpcFileNameParser.TryParse(
            "Game Over II (E) - Game Over II - Side 1A.cdt",
            out CpcFileNameParts parts));

        Assert.Equal("Game Over II (E)", parts.BaseName);
        Assert.Equal("Game Over II", parts.Qualifier);
        Assert.Equal("Side", parts.PartKeyword);
    }

    [Fact]
    public void TryParse_puts_what_follows_the_part_into_the_note()
    {
        Assert.True(CpcFileNameParser.TryParse(
            "Magnum Pack Vol. 1 (E) - Side A - BMX Kidz.cdt",
            out CpcFileNameParts parts));

        Assert.Equal("Magnum Pack Vol. 1 (E)", parts.BaseName);
        Assert.Equal("Side", parts.PartKeyword);
        Assert.Equal("BMX Kidz", parts.Note);
        Assert.Empty(parts.PartTail);
    }

    [Fact]
    public void TryParse_copes_with_a_note_that_mentions_the_word_side()
    {
        Assert.True(CpcFileNameParser.TryParse(
            "Academy - Tau Ceti II (E) - Side A - EACH SIDE A IS DUPLICATED ON SIDE B.cdt",
            out CpcFileNameParts parts));

        Assert.Equal("Academy - Tau Ceti II (E)", parts.BaseName);
        Assert.Equal(CpcMediaFamily.Side, parts.Family);
        Assert.Equal('A', parts.PartSide);
        Assert.Equal("EACH SIDE A IS DUPLICATED ON SIDE B", parts.Note);
    }

    [Theory]
    [InlineData("A\\3D Grand Prix (E).dsk", "A")]
    [InlineData("3D Grand Prix (E).dsk", "")]
    [InlineData("A/Broken Slash (E).dsk", "A")]
    public void TryParse_reads_the_folder_from_either_separator(string relativePath, string expectedFolder)
    {
        Assert.True(CpcFileNameParser.TryParse(relativePath, out CpcFileNameParts parts));

        Assert.Equal(expectedFolder, parts.Folder);
    }

    [Fact]
    public void TryParse_keeps_a_disk_release_apart_from_the_cassette_beside_it()
    {
        // 3D Grand Prix ships as both media under the same name; RomM should see two games, not one six-file game.
        Assert.True(CpcFileNameParser.TryParse("3D Grand Prix (E) - Side A.cdt", out CpcFileNameParts tape));
        Assert.True(CpcFileNameParser.TryParse("3D Grand Prix (E) - Disk 1A.dsk", out CpcFileNameParts disk));

        Assert.NotEqual(tape.GroupKey, disk.GroupKey);
    }

    [Fact]
    public void TryParse_keeps_a_re_release_apart_from_the_original()
    {
        Assert.True(CpcFileNameParser.TryParse("3D Grand Prix (E) - Ubi Soft.cdt", out CpcFileNameParts reRelease));
        Assert.True(CpcFileNameParser.TryParse("3D Grand Prix (E) - Side A.cdt", out CpcFileNameParts original));

        Assert.False(reRelease.IsMultiPart);
        Assert.NotEqual(reRelease.GroupKey, original.GroupKey);
    }

    [Fact]
    public void TryParse_is_case_insensitive_about_the_part_keyword()
    {
        Assert.True(CpcFileNameParser.TryParse("All-Stars (E) - side a.cdt", out CpcFileNameParts parts));

        Assert.Equal(CpcMediaFamily.Side, parts.Family);
        Assert.Equal("All-Stars (E)", parts.BaseName);
    }

    [Fact]
    public void TryParse_orders_parts_by_role_then_number_then_side()
    {
        List<CpcFileNameParts> parts = [];
        foreach (string name in new[]
        {
            "Zork I (E) - Game Disk 1B.dsk",
            "Zork I (E) - Boot Disk.dsk",
            "Zork I (E) - Game Disk 1A.dsk",
            "Zork I (E) - Game Disk 2A.dsk",
        })
        {
            Assert.True(CpcFileNameParser.TryParse(name, out CpcFileNameParts parsed));
            parts.Add(parsed);
        }

        parts.Sort();

        Assert.Equal(
            [
                "Zork I (E) - Boot Disk.dsk",
                "Zork I (E) - Game Disk 1A.dsk",
                "Zork I (E) - Game Disk 1B.dsk",
                "Zork I (E) - Game Disk 2A.dsk",
            ],
            parts.Select(part => part.FileName));
    }

    [Fact]
    public void PartLabel_names_the_qualifier_when_there_is_one()
    {
        Assert.True(CpcFileNameParser.TryParse(
            "ADI Anglais 3eme (E,F) - Environnement - Disk 1A.dsk",
            out CpcFileNameParts parts));

        Assert.Equal("Environnement - Disk 1A", parts.PartLabel);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TryParse_rejects_an_empty_name(string? relativePath)
    {
        Assert.False(CpcFileNameParser.TryParse(relativePath, out _));
    }
}
