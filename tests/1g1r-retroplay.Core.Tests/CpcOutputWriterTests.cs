using _1g1r_retroplay.Core.GamebaseCPC.Models;
using _1g1r_retroplay.Core.GamebaseCPC.Output;
using _1g1r_retroplay.Core.GamebaseCPC.Parsing;

namespace _1g1r_retroplay.Core.Tests;

public sealed class CpcOutputWriterTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "cpc-output-" + Guid.NewGuid().ToString("N"));

    private readonly string source;

    private readonly string output;

    public CpcOutputWriterTests()
    {
        source = Path.Combine(root, "games");
        output = Path.Combine(root, "out");
        Directory.CreateDirectory(source);
        Directory.CreateDirectory(output);
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void RomM_layout_puts_a_single_file_game_at_the_root()
    {
        IReadOnlyList<CpcPlannedSet> plan = Plan(CpcOutputLayout.RomM, Set("T", "3D Grand Prix (E).cdt"));

        CpcPlannedSet planned = Assert.Single(plan);
        Assert.Equal(Path.Combine(output, "3D Grand Prix (E).cdt"), Assert.Single(planned.Files).DestinationPath);
        Assert.Null(planned.PlaylistPath);
    }

    [Fact]
    public void RomM_layout_puts_a_multi_file_game_in_a_folder_of_its_own()
    {
        IReadOnlyList<CpcPlannedSet> plan = Plan(
            CpcOutputLayout.RomM,
            Set("A", "All-Stars (E) - Disk 1A.dsk", "All-Stars (E) - Disk 1B.dsk"));

        CpcPlannedSet planned = Assert.Single(plan);
        Assert.Equal(Path.Combine(output, "All-Stars (E)"), planned.FolderPath);
        Assert.All(
            planned.Files,
            file => Assert.Equal(Path.Combine(output, "All-Stars (E)"), Path.GetDirectoryName(file.DestinationPath)));
        Assert.Equal(2, planned.Files.Count);
    }

    [Fact]
    public void RomM_layout_keeps_two_multi_file_sibling_releases_side_by_side_at_the_root()
    {
        // Same game on disk and on tape: RomM files them as two versions of one game, so both folders sit at
        // the root rather than one nesting inside the other.
        IReadOnlyList<CpcPlannedSet> plan = Plan(
            CpcOutputLayout.RomM,
            Set("A", "All-Stars (E) - Disk 1A.dsk", "All-Stars (E) - Disk 1B.dsk"),
            Set("A", "All-Stars (E) - Side 1A.cdt", "All-Stars (E) - Side 1B.cdt"));

        Assert.Equal(2, plan.Count);
        Assert.All(plan, planned => Assert.Equal(output, Path.GetDirectoryName(planned.FolderPath)));
        Assert.Equal(
            [Path.Combine(output, "All-Stars (E)"), Path.Combine(output, "All-Stars (E) (2)")],
            plan.Select(planned => planned.FolderPath));
    }

    [Fact]
    public void RomM_layout_keeps_single_file_sibling_releases_at_the_root()
    {
        IReadOnlyList<CpcPlannedSet> plan = Plan(
            CpcOutputLayout.RomM,
            Set("T", "3D Grand Prix (E).cdt"),
            Set("T", "3D Grand Prix (E).dsk"));

        Assert.Equal(2, plan.Count);
        Assert.All(plan, planned => Assert.Equal(output, planned.FolderPath));
        Assert.Equal(
            [Path.Combine(output, "3D Grand Prix (E).cdt"), Path.Combine(output, "3D Grand Prix (E).dsk")],
            plan.Select(planned => Assert.Single(planned.Files).DestinationPath));
    }

    [Fact]
    public void RomM_layout_names_the_playlist_after_the_folder_and_lists_the_parts_in_order()
    {
        IReadOnlyList<CpcPlannedSet> plan = Plan(
            CpcOutputLayout.RomM,
            Set("Z", "Zork I (E) - Game Disk.dsk", "Zork I (E) - Boot Disk.dsk"));

        CpcPlannedSet planned = Assert.Single(plan);
        Assert.Equal(Path.Combine(output, "Zork I (E)", "Zork I (E).m3u"), planned.PlaylistPath);

        string content = CpcPlaylistWriter.BuildContent(planned.Files.Select(file => file.DestinationPath));

        Assert.Equal("Zork I (E) - Boot Disk.dsk\r\nZork I (E) - Game Disk.dsk\r\n", content);
    }

    [Fact]
    public void RomM_layout_skips_the_playlist_when_the_user_turns_it_off()
    {
        IReadOnlyList<CpcPlannedSet> plan = Plan(
            CpcOutputLayout.RomM,
            new CpcOutputOptions { OutputFolder = output, WritePlaylist = false },
            Set("A", "All-Stars (E) - Disk 1A.dsk", "All-Stars (E) - Disk 1B.dsk"));

        Assert.Null(Assert.Single(plan).PlaylistPath);
    }

    [Fact]
    public void GameBase_layout_reproduces_the_original_letter_folders()
    {
        IReadOnlyList<CpcPlannedSet> plan = Plan(
            CpcOutputLayout.GameBase,
            Set("A", "All-Stars (E) - Disk 1A.dsk", "All-Stars (E) - Disk 1B.dsk"));

        CpcPlannedSet planned = Assert.Single(plan);
        Assert.Equal(
            Path.Combine(output, "A", "All-Stars (E) - Disk 1A.dsk"),
            planned.Files[0].DestinationPath);
        Assert.Equal(
            Path.Combine(output, "A", "All-Stars (E) - Disk 1B.dsk"),
            planned.Files[1].DestinationPath);
        Assert.Null(planned.PlaylistPath);
    }

    [Fact]
    public void Flatten_layout_puts_every_file_at_the_root()
    {
        IReadOnlyList<CpcPlannedSet> plan = Plan(
            CpcOutputLayout.Flatten,
            Set("A", "All-Stars (E) - Disk 1A.dsk", "All-Stars (E) - Disk 1B.dsk"));

        CpcPlannedSet planned = Assert.Single(plan);
        Assert.All(planned.Files, file => Assert.Equal(output, Path.GetDirectoryName(file.DestinationPath)));
        Assert.Null(planned.PlaylistPath);
    }

    [Fact]
    public void Flatten_layout_numbers_a_name_that_two_games_share()
    {
        // Two letter folders can hold the same file name; flattening must not lose one of them.
        IReadOnlyList<CpcPlannedSet> plan = Plan(
            CpcOutputLayout.Flatten,
            Set("A", "Alpha (E).dsk"),
            Set("B", "Alpha (E).dsk"));

        Assert.Equal(
            [Path.Combine(output, "Alpha (E).dsk"), Path.Combine(output, "Alpha (E) (2).dsk")],
            plan.Select(planned => planned.Files[0].DestinationPath));
    }

    [Fact]
    public void RomM_layout_numbers_a_folder_that_two_games_share()
    {
        IReadOnlyList<CpcPlannedSet> plan = Plan(
            CpcOutputLayout.RomM,
            Set("A", "Alpha (E) - Disk 1A.dsk", "Alpha (E) - Disk 1B.dsk"),
            Set("B", "Alpha (E) - Disk 1A.dsk", "Alpha (E) - Disk 1B.dsk"));

        Assert.Equal(
            [Path.Combine(output, "Alpha (E)"), Path.Combine(output, "Alpha (E) (2)")],
            plan.Select(planned => planned.FolderPath));
    }

    [Fact]
    public void Write_copies_every_file_and_reports_it()
    {
        CpcOutputResult result = CpcOutputWriter.Write(
            [Set("A", "All-Stars (E) - Disk 1A.dsk", "All-Stars (E) - Disk 1B.dsk")],
            new CpcOutputOptions { OutputFolder = output });

        Assert.Equal(2, result.WrittenCount);
        Assert.Equal(0, result.FailedCount);
        Assert.Equal(1, result.MultiFileGameCount);
        Assert.True(File.Exists(Path.Combine(output, "All-Stars (E)", "All-Stars (E) - Disk 1A.dsk")));
        Assert.True(File.Exists(Path.Combine(output, "All-Stars (E)", "All-Stars (E) - Disk 1B.dsk")));
    }

    [Fact]
    public void Write_leaves_a_file_that_is_already_in_place_alone()
    {
        CpcGameSet set = Set("T", "3D Grand Prix (E).cdt");
        CpcOutputOptions options = new() { OutputFolder = output };

        CpcOutputWriter.Write([set], options);
        CpcOutputResult second = CpcOutputWriter.Write([set], options);

        Assert.Equal(0, second.WrittenCount);
        Assert.Equal(1, second.AlreadyPresentCount);
    }

    [Fact]
    public void Write_writes_the_playlist_beside_a_multi_file_game()
    {
        CpcOutputResult result = CpcOutputWriter.Write(
            [Set("Z", "Zork I (E) - Game Disk.dsk", "Zork I (E) - Boot Disk.dsk")],
            new CpcOutputOptions { OutputFolder = output });

        string playlist = Path.Combine(output, "Zork I (E)", "Zork I (E).m3u");
        Assert.True(File.Exists(playlist));
        Assert.Equal(playlist, Assert.Single(result.Sets).PlaylistPath);
        Assert.Equal(
            ["Zork I (E) - Boot Disk.dsk", "Zork I (E) - Game Disk.dsk"],
            File.ReadAllLines(playlist));
    }

    [Fact]
    public void Write_does_not_write_a_playlist_for_a_single_file_game()
    {
        CpcOutputResult result = CpcOutputWriter.Write(
            [Set("T", "3D Grand Prix (E).cdt")],
            new CpcOutputOptions { OutputFolder = output });

        Assert.Equal(0, result.PlaylistCount);
        Assert.Empty(Directory.GetFiles(output, "*.m3u", SearchOption.AllDirectories));
    }

    [Fact]
    public void Write_reports_a_source_file_that_has_vanished_rather_than_throwing()
    {
        CpcGameSet set = Set("T", "3D Grand Prix (E).cdt");
        File.Delete(set.Primary.FullPath);

        CpcOutputResult result = CpcOutputWriter.Write([set], new CpcOutputOptions { OutputFolder = output });

        Assert.Equal(1, result.FailedCount);
        Assert.Equal(0, result.WrittenCount);
        Assert.Contains("missing", Assert.Single(result.Files).Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Write_copies_and_verifies_without_losing_the_source()
    {
        CpcGameSet set = Set("T", "3D Grand Prix (E).cdt");

        CpcOutputResult result = CpcOutputWriter.Write(
            [set],
            new CpcOutputOptions { OutputFolder = output, Mode = CpcCopyMode.CopyAndVerify });

        Assert.Equal(1, result.WrittenCount);
        Assert.True(File.Exists(set.Primary.FullPath));
        Assert.True(File.Exists(Path.Combine(output, "3D Grand Prix (E).cdt")));
    }

    [Fact]
    public void Write_moves_and_removes_the_source()
    {
        CpcGameSet set = Set("T", "3D Grand Prix (E).cdt");

        CpcOutputResult result = CpcOutputWriter.Write(
            [set],
            new CpcOutputOptions { OutputFolder = output, Mode = CpcCopyMode.Move });

        Assert.Equal(1, result.WrittenCount);
        Assert.False(File.Exists(set.Primary.FullPath));
        Assert.True(File.Exists(Path.Combine(output, "3D Grand Prix (E).cdt")));
    }

    [Fact]
    public void Write_writes_the_manifest_and_the_report_when_asked()
    {
        CpcOutputResult result = CpcOutputWriter.Write(
            [Set("T", "3D Grand Prix (E).cdt")],
            new CpcOutputOptions { OutputFolder = output, WriteManifest = true, WriteReport = true });

        Assert.True(File.Exists(result.ManifestPath));
        Assert.True(File.Exists(result.ReportPath));
        Assert.Equal(CpcOutputWriter.ManifestFileName, Path.GetFileName(result.ManifestPath));
        Assert.Equal(CpcOutputWriter.ReportFileName, Path.GetFileName(result.ReportPath));
    }

    [Fact]
    public void Write_leaves_the_manifest_and_the_report_out_by_default()
    {
        CpcOutputResult result = CpcOutputWriter.Write(
            [Set("T", "3D Grand Prix (E).cdt")],
            new CpcOutputOptions { OutputFolder = output });

        Assert.Null(result.ManifestPath);
        Assert.Null(result.ReportPath);
        Assert.Empty(Directory.GetFiles(output, "*.csv"));
        Assert.False(File.Exists(Path.Combine(output, CpcOutputWriter.ReportFileName)));
    }

    [Fact]
    public void Write_sanitises_a_game_name_that_cannot_be_a_folder_name()
    {
        CpcOutputResult result = CpcOutputWriter.Write(
            [Set("E", "Er-Bert (E) - Disk 1A.dsk", "Er-Bert (E) - Disk 1B.dsk", gameName: "Er*Bert (E)")],
            new CpcOutputOptions { OutputFolder = output });

        Assert.Equal(
            Path.Combine(output, "Er-Bert (E)"),
            Assert.Single(result.Sets).FolderPath);
    }

    private IReadOnlyList<CpcPlannedSet> Plan(CpcOutputLayout layout, params CpcGameSet[] sets) =>
        Plan(layout, new CpcOutputOptions { OutputFolder = output, Layout = layout }, sets);

    private IReadOnlyList<CpcPlannedSet> Plan(CpcOutputLayout layout, CpcOutputOptions options, params CpcGameSet[] sets) =>
        CpcOutputWriter.BuildPlan(sets, options with { Layout = layout });

    /// <summary>Writes the named files to a letter folder and resolves the first one into a whole set.</summary>
    private CpcGameSet Set(string folder, string first, string? second = null, string? gameName = null)
    {
        List<string> names = second is null ? [first] : [first, second];

        foreach (string name in names)
        {
            string directory = Path.Combine(source, folder);
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, name);
            if (!File.Exists(path))
            {
                File.WriteAllText(path, name);
            }
        }

        CpcFileNameParser.TryParse(folder + "\\" + first, out CpcFileNameParts parts);

        CpcGame game = new()
        {
            Id = 1,
            Name = gameName ?? parts.BaseName,
            Filename = folder + "\\" + first,
        };

        return CpcLibraryIndex.Build(source).Resolve(game)
            ?? throw new InvalidOperationException($"'{first}' was not indexed.");
    }
}
