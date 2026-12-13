using _1g1r_retroplay.Core.GamebaseCPC.Models;
using _1g1r_retroplay.Core.GamebaseCPC.Parsing;

namespace _1g1r_retroplay.Core.Tests;

public sealed class CpcLibraryIndexTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "cpc-index-" + Guid.NewGuid().ToString("N"));

    public CpcLibraryIndexTests() => Directory.CreateDirectory(root);

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Resolve_collects_every_disk_of_a_multi_disk_game()
    {
        Write("A", "All-Stars (E) - Disk 1A.dsk");
        Write("A", "All-Stars (E) - Disk 1B.dsk");
        Write("A", "All-Stars (E) - Disk 2A.dsk");
        Write("A", "All-Stars (E) - Disk 2B.dsk");

        CpcGameSet? set = CpcLibraryIndex.Build(root).Resolve(Game("All-Stars (E)", "A\\All-Stars (E) - Disk 1A.dsk"));

        Assert.NotNull(set);
        Assert.True(set.IsMultiFile);
        Assert.Equal(4, set.Files.Count);
        Assert.Equal(
            [
                "All-Stars (E) - Disk 1A.dsk",
                "All-Stars (E) - Disk 1B.dsk",
                "All-Stars (E) - Disk 2A.dsk",
                "All-Stars (E) - Disk 2B.dsk",
            ],
            set.Files.Select(file => file.Parts.FileName));
    }

    [Fact]
    public void Resolve_leaves_the_cassette_release_of_the_same_game_out_of_the_disk_set()
    {
        Write("A", "All-Stars (E) - Disk 1A.dsk");
        Write("A", "All-Stars (E) - Disk 1B.dsk");
        Write("A", "All-Stars (E) - Side 1A.cdt");
        Write("A", "All-Stars (E) - Side 1B.cdt");

        CpcGameSet? set = CpcLibraryIndex.Build(root).Resolve(Game("All-Stars (E)", "A\\All-Stars (E) - Disk 1A.dsk"));

        Assert.NotNull(set);
        Assert.All(set.Files, file => Assert.Equal(".dsk", file.Parts.Extension));
        Assert.Equal(CpcMediaFamily.Disk, set.Primary.Parts.Family);
    }

    [Fact]
    public void Resolve_collects_a_boot_disk_that_sits_beside_the_game_disk()
    {
        Write("Z", "Zork I (E) - Boot Disk.dsk");
        Write("Z", "Zork I (E) - Game Disk.dsk");

        CpcGameSet? set = CpcLibraryIndex.Build(root).Resolve(Game("Zork I (E)", "Z\\Zork I (E) - Boot Disk.dsk"));

        Assert.NotNull(set);
        Assert.Equal(
            ["Zork I (E) - Boot Disk.dsk", "Zork I (E) - Game Disk.dsk"],
            set.Files.Select(file => file.Parts.FileName));
    }

    [Fact]
    public void Resolve_keeps_the_family_the_database_names_ahead_of_another_family_numbered_the_same_way()
    {
        // ADI Francais 5eme numbers both of its families 1A/1B, so ordering by disk number alone would
        // interleave them and ask the emulator for the application disk before the environment disk.
        Write("A", "ADI Francais 5eme (F) - Environnement - Disk 1A.dsk");
        Write("A", "ADI Francais 5eme (F) - Environnement - Disk 1B.dsk");
        Write("A", "ADI Francais 5eme (F) - Application - Disk 1A.dsk");
        Write("A", "ADI Francais 5eme (F) - Application - Disk 1B.dsk");

        CpcGameSet? set = CpcLibraryIndex.Build(root).Resolve(
            Game("ADI Francais 5eme (F)", "A\\ADI Francais 5eme (F) - Environnement - Disk 1A.dsk"));

        Assert.NotNull(set);
        Assert.Equal(
            [
                "ADI Francais 5eme (F) - Environnement - Disk 1A.dsk",
                "ADI Francais 5eme (F) - Environnement - Disk 1B.dsk",
                "ADI Francais 5eme (F) - Application - Disk 1A.dsk",
                "ADI Francais 5eme (F) - Application - Disk 1B.dsk",
            ],
            set.Files.Select(file => file.Parts.FileName));
    }

    [Fact]
    public void Resolve_orders_the_parts_the_same_way_whichever_family_the_database_names()
    {
        Write("A", "ADI Anglais 3eme (E,F) - Environnement - Disk 1A.dsk");
        Write("A", "ADI Anglais 3eme (E,F) - Environnement - Disk 1B.dsk");
        Write("A", "ADI Anglais 3eme (E,F) - Application - Disk 2A.dsk");
        Write("A", "ADI Anglais 3eme (E,F) - Application - Disk 2B.dsk");

        CpcGameSet? set = CpcLibraryIndex.Build(root).Resolve(
            Game("ADI Anglais 3eme (E,F)", "A\\ADI Anglais 3eme (E,F) - Application - Disk 2A.dsk"));

        Assert.NotNull(set);
        Assert.Equal(
            [
                "ADI Anglais 3eme (E,F) - Application - Disk 2A.dsk",
                "ADI Anglais 3eme (E,F) - Application - Disk 2B.dsk",
                "ADI Anglais 3eme (E,F) - Environnement - Disk 1A.dsk",
                "ADI Anglais 3eme (E,F) - Environnement - Disk 1B.dsk",
            ],
            set.Files.Select(file => file.Parts.FileName));
    }

    [Fact]
    public void Resolve_returns_one_file_for_a_game_that_is_a_single_image()
    {
        Write("T", "3D Grand Prix (E).cdt");
        Write("T", "3D Grand Prix (E) - Side A.cdt");

        CpcGameSet? set = CpcLibraryIndex.Build(root).Resolve(Game("3D Grand Prix (E)", "T\\3D Grand Prix (E).cdt"));

        Assert.NotNull(set);
        Assert.False(set.IsMultiFile);
        Assert.Equal("3D Grand Prix (E).cdt", Assert.Single(set.Files).Parts.FileName);
    }

    [Fact]
    public void Resolve_returns_null_when_the_named_file_is_not_in_the_collection()
    {
        Write("T", "3D Grand Prix (E).cdt");

        Assert.Null(CpcLibraryIndex.Build(root).Resolve(Game("Missing (E)", "T\\Missing (E).dsk")));
    }

    [Fact]
    public void Find_falls_back_to_the_file_name_when_the_database_names_the_wrong_folder()
    {
        Write("H", "Hero Quest (E) - Disk 1A.dsk");

        CpcLibraryFile? found = CpcLibraryIndex.Build(root).Find("Hero Quest (E)\\Hero Quest (E) - Disk 1A.dsk");

        Assert.NotNull(found);
        Assert.Equal("Hero Quest (E) - Disk 1A.dsk", found.Parts.FileName);
    }

    [Fact]
    public void Build_skips_the_raw_folder_because_the_database_never_names_it()
    {
        Write("RAW", "Something (E).raw");
        Write("A", "Alpha (E).dsk");

        CpcLibraryIndex index = CpcLibraryIndex.Build(root);

        Assert.Equal(["Alpha (E).dsk"], index.Files.Select(file => file.Parts.FileName));
    }

    [Fact]
    public void Build_counts_one_group_per_multi_part_game()
    {
        Write("A", "Alpha (E) - Disk 1A.dsk");
        Write("A", "Alpha (E) - Disk 1B.dsk");
        Write("B", "Beta (E).cdt");

        CpcLibraryIndex index = CpcLibraryIndex.Build(root);

        Assert.Equal(3, index.Files.Count);
        Assert.Equal(1, index.GroupCount);
    }

    [Fact]
    public void Build_returns_an_empty_index_for_a_missing_folder()
    {
        CpcLibraryIndex index = CpcLibraryIndex.Build(Path.Combine(root, "does-not-exist"));

        Assert.Empty(index.Files);
        Assert.Equal(0, index.GroupCount);
    }

    private void Write(string folder, string fileName)
    {
        string directory = Path.Combine(root, folder);
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, fileName), fileName);
    }

    private static CpcGame Game(string name, string filename) =>
        new() { Id = 1, Name = name, Filename = filename };
}
