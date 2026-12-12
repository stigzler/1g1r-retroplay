using System.IO.Compression;

using _1g1r_retroplay.Core.GamebaseST.Models;
using _1g1r_retroplay.Core.GamebaseST.Output;
using _1g1r_retroplay.Core.GamebaseST.Parsing;

namespace _1g1r_retroplay.Core.Tests;

/// <summary>
/// RetroArch pulls only the first disk image out of an archive, so a multi-disk game has to become a folder
/// of images plus an <c>.m3u</c> to be playable at all.
/// </summary>
public sealed class GamebasePlaylistOutputTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "gbst-playlist-" + Guid.NewGuid().ToString("N"));

    public GamebasePlaylistOutputTests() => Directory.CreateDirectory(root);

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void BuildPlan_turns_a_multi_disk_archive_into_a_playlist_when_asked()
    {
        GamebaseEntry entry = CreateSource("ST", "Amberstar.zip", "Amberstar (Disk 1 of 9).st", "Amberstar (Disk 2 of 9).st");
        string output = Path.Combine(root, "out");

        GamebasePlannedFile planned = Assert.Single(GamebaseOutputWriter.BuildPlan(
            [entry],
            new GamebaseOutputOptions { OutputFolder = output, MultiDiskMode = GamebaseMultiDiskMode.Unpack }));

        Assert.Equal(GamebaseOutputKind.Playlist, planned.Kind);
        Assert.Equal(Path.Combine(output, "Amberstar", "Amberstar.m3u"), planned.DestinationPath);
    }

    [Fact]
    public void BuildPlan_embeds_a_playlist_in_the_same_flat_zip_by_default()
    {
        GamebaseEntry entry = CreateSource("ST", "Air Support.zip", "Air Support1.st", "Air Support2.st");
        string output = Path.Combine(root, "out");

        GamebasePlannedFile planned = Assert.Single(GamebaseOutputWriter.BuildPlan(
            [entry],
            new GamebaseOutputOptions { OutputFolder = output }));

        Assert.Equal(GamebaseOutputKind.EmbeddedPlaylist, planned.Kind);
        Assert.Equal(Path.Combine(output, "Air Support.zip"), planned.DestinationPath);
    }

    [Fact]
    public void BuildPlan_leaves_a_single_disk_archive_alone()
    {
        GamebaseEntry entry = CreateSource("ST", "Goldrunner.zip", "Goldrunner.st");
        string output = Path.Combine(root, "out");

        GamebasePlannedFile planned = Assert.Single(GamebaseOutputWriter.BuildPlan(
            [entry],
            new GamebaseOutputOptions { OutputFolder = output }));

        Assert.Equal(GamebaseOutputKind.Archive, planned.Kind);
        Assert.Equal(Path.Combine(output, "Goldrunner.zip"), planned.DestinationPath);
    }

    [Fact]
    public void BuildPlan_never_expands_a_hard_disk_install()
    {
        GamebaseEntry entry = CreateSource(
            GamebaseTier.HardDisk,
            "Wonderland.zip",
            "Harddisk.zip",
            "BOOT.ST",
            "GamebaseST.txt");

        GamebasePlannedFile planned = Assert.Single(GamebaseOutputWriter.BuildPlan(
            [entry],
            new GamebaseOutputOptions { OutputFolder = Path.Combine(root, "out") }));

        Assert.Equal(GamebaseOutputKind.Archive, planned.Kind);
    }

    [Fact]
    public void BuildPlan_can_leave_multi_disk_archives_zipped()
    {
        GamebaseEntry entry = CreateSource("ST", "Amberstar.zip", "Amberstar (Disk 1 of 9).st", "Amberstar (Disk 2 of 9).st");

        GamebasePlannedFile planned = Assert.Single(GamebaseOutputWriter.BuildPlan(
            [entry],
            new GamebaseOutputOptions
            {
                OutputFolder = Path.Combine(root, "out"),
                MultiDiskMode = GamebaseMultiDiskMode.AsIs,
            }));

        Assert.Equal(GamebaseOutputKind.Archive, planned.Kind);
    }

    [Fact]
    public void Write_extracts_the_images_and_writes_an_m3u_in_disk_order()
    {
        GamebaseEntry entry = CreateSource(
            "ST",
            "Amberstar.zip",
            "Amberstar (Disk 2 of 9).st",
            "Amberstar (Disk 10 of 9).st",
            "Amberstar (Disk 1 of 9).st",
            "notes.txt");

        string output = Path.Combine(root, "out");
        GamebaseOutputResult result = GamebaseOutputWriter.Write(
            [entry],
            new GamebaseOutputOptions { OutputFolder = output, MultiDiskMode = GamebaseMultiDiskMode.Unpack });

        GamebaseOutputFile file = Assert.Single(result.Files);
        Assert.Equal(GamebaseWriteOutcome.Written, file.Outcome);
        Assert.Equal(GamebaseOutputKind.Playlist, file.Kind);

        string playlist = Path.Combine(output, "Amberstar", "Amberstar.m3u");
        Assert.Equal(
            [
                "Amberstar (Disk 1 of 9).st",
                "Amberstar (Disk 2 of 9).st",
                "Amberstar (Disk 10 of 9).st",
            ],
            File.ReadAllLines(playlist));

        // RetroArch resolves an .m3u against the folder the playlist is in, so the disks have to sit beside it.
        string images = Path.GetDirectoryName(playlist)!;
        Assert.All(
            File.ReadAllLines(playlist),
            line => Assert.True(File.Exists(Path.Combine(images, line)), line + " is not beside the playlist"));
        Assert.False(File.Exists(Path.Combine(images, "notes.txt")));
        Assert.False(File.Exists(Path.Combine(output, "Amberstar.zip")));
    }

    [Fact]
    public void Write_is_a_no_op_the_second_time_round()
    {
        GamebaseEntry entry = CreateSource("ST", "Amberstar.zip", "Amberstar (Disk 1 of 9).st", "Amberstar (Disk 2 of 9).st");
        string output = Path.Combine(root, "out");
        GamebaseOutputOptions options = new() { OutputFolder = output, MultiDiskMode = GamebaseMultiDiskMode.Unpack };

        GamebaseOutputWriter.Write([entry], options);
        GamebaseOutputResult second = GamebaseOutputWriter.Write([entry], options);

        Assert.Equal(0, second.WrittenCount);
        Assert.Equal(1, second.AlreadyPresentCount);
    }

    [Fact]
    public void Write_move_deletes_the_source_after_the_playlist_is_built()
    {
        GamebaseEntry entry = CreateSource("ST", "Amberstar.zip", "Amberstar (Disk 1 of 9).st", "Amberstar (Disk 2 of 9).st");
        string output = Path.Combine(root, "out");

        GamebaseOutputResult result = GamebaseOutputWriter.Write(
            [entry],
            new GamebaseOutputOptions
            {
                OutputFolder = output,
                Mode = GamebaseOutputMode.Move,
                MultiDiskMode = GamebaseMultiDiskMode.Unpack,
            });

        Assert.Equal(GamebaseWriteOutcome.Written, Assert.Single(result.Files).Outcome);
        Assert.False(File.Exists(entry.FullPath));
        Assert.True(File.Exists(Path.Combine(output, "Amberstar", "Amberstar.m3u")));
    }

    [Fact]
    public void Write_fails_cleanly_when_the_archive_holds_no_images()
    {
        GamebaseEntry entry = CreateSource("ST", "Empty.zip", "readme.txt");
        entry = WithDiskCount(entry, 2);

        GamebaseOutputResult result = GamebaseOutputWriter.Write(
            [entry],
            new GamebaseOutputOptions { OutputFolder = Path.Combine(root, "out"), MultiDiskMode = GamebaseMultiDiskMode.Unpack });

        GamebaseOutputFile file = Assert.Single(result.Files);
        Assert.Equal(GamebaseWriteOutcome.Failed, file.Outcome);
        Assert.Contains("no disk images", file.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Write_never_lists_a_steem_sidecar_as_a_disk()
    {
        // Amberstar ships blank save disks, each with a .steembpb sidecar that is 71 bytes long.
        GamebaseEntry entry = CreateSource(
            "ST",
            "Amberstar.zip",
            "Amberstar1.st",
            "Amberstar2.st",
            "Blank Disk.st",
            "Blank Disk.st.steembpb");

        string output = Path.Combine(root, "out");
        GamebaseOutputWriter.Write(
            [entry],
            new GamebaseOutputOptions { OutputFolder = output, MultiDiskMode = GamebaseMultiDiskMode.Unpack });

        Assert.DoesNotContain(
            File.ReadAllLines(Path.Combine(output, "Amberstar", "Amberstar.m3u")),
            line => line.EndsWith(".steembpb", StringComparison.OrdinalIgnoreCase));

        Assert.False(File.Exists(Path.Combine(output, "Amberstar", "Blank Disk.st.steembpb")));
    }

    [Fact]
    public void Write_embeds_the_playlist_as_the_last_member_so_a_direct_load_still_boots()
    {
        // RetroArch hands the core the first archive member with an extension the core accepts, and the Hatari
        // core accepts m3u. Listing the playlist last leaves a plain zip load behaving exactly as it does today.
        GamebaseEntry entry = CreateSource(
            "ST",
            "Air Support.zip",
            "Air Support1.st",
            "Air Support2.st",
            "GamebaseST.txt");

        string output = Path.Combine(root, "out");
        GamebaseOutputResult result = GamebaseOutputWriter.Write(
            [entry],
            new GamebaseOutputOptions { OutputFolder = output });

        GamebaseOutputFile file = Assert.Single(result.Files);
        Assert.Equal(GamebaseOutputKind.EmbeddedPlaylist, file.Kind);
        Assert.Equal(GamebaseWriteOutcome.Written, file.Outcome);

        string archivePath = Path.Combine(output, "Air Support.zip");
        using ZipArchive archive = ZipFile.OpenRead(archivePath);

        Assert.Equal("Air Support.m3u", archive.Entries[^1].FullName);
        Assert.Equal("Air Support1.st", archive.Entries[0].FullName);
        Assert.Equal(4, archive.Entries.Count);
    }

    [Fact]
    public void Write_embeds_disk_names_in_order_and_skips_sidecars()
    {
        GamebaseEntry entry = CreateSource(
            "ST",
            "Amberstar.zip",
            "Amberstar (Disk 2 of 9).st",
            "Blank Disk.st",
            "Blank Disk.st.steembpb",
            "Amberstar (Disk 1 of 9).st");

        string output = Path.Combine(root, "out");
        GamebaseOutputWriter.Write([entry], new GamebaseOutputOptions { OutputFolder = output });

        string[] playlist = ReadEmbeddedPlaylist(Path.Combine(output, "Amberstar.zip"));

        // Unnumbered images sort first (a boot disk), then numbered disks in numeric order.
        Assert.Equal(["Blank Disk.st", "Amberstar (Disk 1 of 9).st", "Amberstar (Disk 2 of 9).st"], playlist);
    }

    [Fact]
    public void Write_embedding_is_a_no_op_the_second_time_round()
    {
        GamebaseEntry entry = CreateSource("ST", "Air Support.zip", "Air Support1.st", "Air Support2.st");
        string output = Path.Combine(root, "out");
        GamebaseOutputOptions options = new() { OutputFolder = output };

        GamebaseOutputWriter.Write([entry], options);
        GamebaseOutputResult second = GamebaseOutputWriter.Write([entry], options);

        Assert.Equal(0, second.WrittenCount);
        Assert.Equal(1, second.AlreadyPresentCount);

        // Still exactly one playlist, so the second run did not append a duplicate.
        using ZipArchive archive = ZipFile.OpenRead(Path.Combine(output, "Air Support.zip"));
        Assert.Equal(
            1,
            archive.Entries.Count(member => member.FullName.EndsWith(".m3u", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void Write_embedding_in_move_mode_deletes_the_source()
    {
        GamebaseEntry entry = CreateSource("ST", "Air Support.zip", "Air Support1.st", "Air Support2.st");

        GamebaseOutputWriter.Write(
            [entry],
            new GamebaseOutputOptions
            {
                OutputFolder = Path.Combine(root, "out"),
                Mode = GamebaseOutputMode.Move,
            });

        Assert.False(File.Exists(entry.FullPath));
        Assert.True(File.Exists(Path.Combine(root, "out", "Air Support.zip")));
    }

    [Fact]
    public void Write_never_embeds_a_playlist_in_a_single_disk_archive()
    {
        GamebaseEntry entry = CreateSource("ST", "Goldrunner.zip", "Goldrunner.st");

        string output = Path.Combine(root, "out");
        GamebaseOutputWriter.Write([entry], new GamebaseOutputOptions { OutputFolder = output });

        using ZipArchive archive = ZipFile.OpenRead(Path.Combine(output, "Goldrunner.zip"));
        Assert.DoesNotContain(archive.Entries, member => member.FullName.EndsWith(".m3u", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ClassifyKind_needs_no_output_folder_so_the_preview_can_run_before_one_is_chosen()
    {
        GamebaseEntry single = CreateSource("ST", "Goldrunner.zip", "Goldrunner.st");
        GamebaseEntry multi = CreateSource("ST", "Amberstar.zip", "Amberstar (Disk 1 of 9).st", "Amberstar (Disk 2 of 9).st");
        GamebaseEntry hardDisk = CreateSource(
            "HD",
            "Maddog Williams.zip",
            "BOOT.st",
            "Harddisk.zip");

        Assert.Equal(GamebaseOutputKind.Archive, GamebaseOutputWriter.ClassifyKind(single, GamebaseMultiDiskMode.EmbedPlaylist));
        Assert.Equal(GamebaseOutputKind.Archive, GamebaseOutputWriter.ClassifyKind(single, GamebaseMultiDiskMode.Unpack));
        Assert.Equal(GamebaseOutputKind.Archive, GamebaseOutputWriter.ClassifyKind(single, GamebaseMultiDiskMode.AsIs));

        Assert.Equal(GamebaseOutputKind.EmbeddedPlaylist, GamebaseOutputWriter.ClassifyKind(multi, GamebaseMultiDiskMode.EmbedPlaylist));
        Assert.Equal(GamebaseOutputKind.Playlist, GamebaseOutputWriter.ClassifyKind(multi, GamebaseMultiDiskMode.Unpack));
        Assert.Equal(GamebaseOutputKind.Archive, GamebaseOutputWriter.ClassifyKind(multi, GamebaseMultiDiskMode.AsIs));

        // A hard-disk install is one archive however many files it holds, so no mode expands it.
        Assert.Equal(GamebaseOutputKind.Archive, GamebaseOutputWriter.ClassifyKind(hardDisk, GamebaseMultiDiskMode.EmbedPlaylist));
        Assert.Equal(GamebaseOutputKind.Archive, GamebaseOutputWriter.ClassifyKind(hardDisk, GamebaseMultiDiskMode.Unpack));
    }

    [Fact]
    public void BuildPlan_refuses_an_empty_output_folder()
    {
        GamebaseEntry entry = CreateSource("ST", "Goldrunner.zip", "Goldrunner.st");

        // The UI previews before the user has picked a destination, so it must not call BuildPlan yet.
        Assert.Throws<ArgumentException>(() =>
            GamebaseOutputWriter.BuildPlan([entry], new GamebaseOutputOptions { OutputFolder = "  " }));
    }

    private static string[] ReadEmbeddedPlaylist(string archivePath)
    {
        using ZipArchive archive = ZipFile.OpenRead(archivePath);
        ZipArchiveEntry playlist = Assert.Single(
            archive.Entries,
            member => member.FullName.EndsWith(".m3u", StringComparison.OrdinalIgnoreCase));

        using StreamReader reader = new(playlist.Open());
        return reader.ReadToEnd()
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.TrimEnd('\r'))
            .ToArray();
    }

    private static GamebaseEntry WithDiskCount(GamebaseEntry entry, int diskCount) =>
        new(entry.Parts, entry.FullPath, entry.Tier, diskCount, entry.Size);    private GamebaseEntry CreateSource(string tier, string fileName, params string[] members)
    {
        string folder = Path.Combine(root, "src", tier);
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, fileName);

        using (ZipArchive archive = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            foreach (string member in members)
            {
                using StreamWriter writer = new(archive.CreateEntry(member).Open());
                writer.Write(member);
            }
        }

        Assert.True(GamebaseFileNameParser.TryParse(fileName, out GamebaseFileNameParts? parts));
        Assert.NotNull(parts);

        return new GamebaseEntry(parts, path, tier, members.Length, new FileInfo(path).Length);
    }
}
