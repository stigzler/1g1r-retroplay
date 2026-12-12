using System.IO.Compression;

using _1g1r_retroplay.Core.GamebaseST.Models;
using _1g1r_retroplay.Core.GamebaseST.Parsing;

namespace _1g1r_retroplay.Core.Tests;

/// <summary>
/// The scanner reads the folder to decide the tier, but a hard-disk install is recognisable from its payload and
/// must not be mistaken for a multi-disk floppy game.
/// </summary>
public sealed class GamebaseFolderScannerTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "gbst-scan-" + Guid.NewGuid().ToString("N"));

    public GamebaseFolderScannerTests() => Directory.CreateDirectory(root);

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Scan_assigns_the_tier_from_the_top_level_folder()
    {
        CreateArchive("ST", "A", "Goldrunner.zip", "Goldrunner.st");
        CreateArchive("STX", "A", "Alpha Waves.zip", "Alpha Waves.stx");

        GamebaseScanResult result = GamebaseFolderScanner.Scan(root);

        Assert.Equal(2, result.Entries.Count);
        Assert.Equal(GamebaseTier.Standard, result.Entries.Single(entry => entry.FileName == "Goldrunner.zip").Tier);
        Assert.Equal(GamebaseTier.Stx, result.Entries.Single(entry => entry.FileName == "Alpha Waves.zip").Tier);
    }

    [Fact]
    public void Scan_counts_every_disk_image_in_an_archive()
    {
        CreateArchive("ST", "A", "Amberstar.zip", "Amberstar (Disk 1 of 3).st", "Amberstar (Disk 2 of 3).st", "notes.txt");

        GamebaseEntry entry = Assert.Single(GamebaseFolderScanner.Scan(root).Entries);

        Assert.Equal(2, entry.DiskCount);
    }

    [Fact]
    public void Scan_treats_a_single_image_as_one_disk()
    {
        CreateArchive("ST", "A", "Goldrunner.zip", "Goldrunner.st", "GamebaseST.txt");

        GamebaseEntry entry = Assert.Single(GamebaseFolderScanner.Scan(root).Entries);

        Assert.Equal(1, entry.DiskCount);
    }

    [Fact]
    public void Scan_does_not_count_a_steem_sidecar_as_a_disk()
    {
        CreateArchive(
            "ST",
            "A",
            "Amberstar.zip",
            "Amberstar1.st",
            "Amberstar2.st",
            "Amberstar3.st",
            "Blank Disk.st",
            "Blank Disk.st.steembpb",
            "Blank Disk (2).st",
            "Blank Disk (2).st.steembpb");

        GamebaseEntry entry = Assert.Single(GamebaseFolderScanner.Scan(root).Entries);

        Assert.Equal(5, entry.DiskCount);
    }

    [Fact]
    public void Scan_reranks_a_hard_disk_install_that_sits_in_the_floppy_tier()
    {
        // The real collection has exactly this: an HD payload filed under ST.
        CreateArchive(
            "ST",
            "A",
            "Adventures of Maddog Williams, The.zip",
            "BOOT.st",
            "Harddisk.zip",
            "GamebaseST.txt");

        GamebaseEntry entry = Assert.Single(GamebaseFolderScanner.Scan(root).Entries);

        Assert.Equal(GamebaseTier.HardDisk, entry.Tier);
        Assert.Equal(1, entry.DiskCount);
    }

    [Fact]
    public void Scan_keeps_a_hard_disk_install_in_the_hard_disk_tier_at_one_disk()
    {
        CreateArchive("HD", "W", "Wonderland (HD).zip", "BOOT.st", "Harddisk.zip", "GamebaseST.txt");

        GamebaseEntry entry = Assert.Single(GamebaseFolderScanner.Scan(root).Entries);

        Assert.Equal(GamebaseTier.HardDisk, entry.Tier);
        Assert.Equal(1, entry.DiskCount);
    }

    [Fact]
    public void Scan_reports_tier_folders_that_are_missing()
    {
        CreateArchive("ST", "A", "Goldrunner.zip", "Goldrunner.st");

        GamebaseScanResult result = GamebaseFolderScanner.Scan(root);

        Assert.Contains(GamebaseTier.Stx, result.MissingTiers);
        Assert.Contains(GamebaseTier.HardDisk, result.MissingTiers);
        Assert.DoesNotContain(GamebaseTier.Standard, result.MissingTiers);
    }

    [Fact]
    public void Scan_ignores_archives_outside_a_tier_folder()
    {
        string folder = Path.Combine(root, "Loose");
        Directory.CreateDirectory(folder);
        CreateZip(Path.Combine(folder, "Goldrunner.zip"), "Goldrunner.st");

        GamebaseScanResult result = GamebaseFolderScanner.Scan(root);

        Assert.Empty(result.Entries);
        Assert.Empty(result.Skipped);
    }

    [Fact]
    public void Scan_skips_a_file_with_no_usable_title()
    {
        CreateArchive("ST", "A", "(1987)(Diamond).zip", "Untitled.st");

        GamebaseScanResult result = GamebaseFolderScanner.Scan(root);

        Assert.Empty(result.Entries);
        GamebaseSkippedFile skipped = Assert.Single(result.Skipped);
        Assert.Equal("(1987)(Diamond).zip", skipped.FileName);
        Assert.Contains("title", skipped.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Scan_throws_when_the_root_does_not_exist()
    {
        Assert.Throws<DirectoryNotFoundException>(() =>
            GamebaseFolderScanner.Scan(Path.Combine(root, "not-there")));
    }

    private void CreateArchive(string tier, string letter, string fileName, params string[] members)
    {
        string folder = Path.Combine(root, tier, letter);
        Directory.CreateDirectory(folder);
        CreateZip(Path.Combine(folder, fileName), members);
    }

    private static void CreateZip(string path, params string[] members)
    {
        using ZipArchive archive = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (string member in members)
        {
            using StreamWriter writer = new(archive.CreateEntry(member).Open());
            writer.Write(member);
        }
    }
}
