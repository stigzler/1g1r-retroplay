using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

using _1g1r_retroplay.Core.GamebaseST.Models;
using _1g1r_retroplay.Core.GamebaseST.Parsing;

namespace _1g1r_retroplay.Core.GamebaseST.Output;

/// <summary>One kept archive and the path it will be written to.</summary>
public sealed record GamebasePlannedFile(
    GamebaseEntry Entry,
    string DestinationPath,
    bool RenamedForCollision,
    GamebaseOutputKind Kind);

/// <summary>
/// Writes the kept archives of an Atari ST 1G1R set into an output folder.
/// </summary>
/// <remarks>
/// The plan is built separately from the write so the UI can show exactly what will happen before anything
/// touches the disk. Archives already present in the output folder with the same size are treated as done,
/// which makes a second run a no-op.
/// </remarks>
public static class GamebaseOutputWriter
{
    public const string ManifestFileName = "gamebasest-manifest.csv";

    private static readonly System.Text.RegularExpressions.Regex DiskNumberPattern = new(
        @"\(?\bDisk\s*(\d+)",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// What an archive becomes in the output folder. Depends only on the archive and the mode, never on the
    /// destination, so the UI can describe the plan before the user has chosen an output folder.
    /// </summary>
    public static GamebaseOutputKind ClassifyKind(GamebaseEntry entry, GamebaseMultiDiskMode multiDiskMode)
    {
        ArgumentNullException.ThrowIfNull(entry);

        // A hard-disk install is one archive however many files it holds, and its internal layout is not
        // something RetroArch can use, so it is never expanded into a playlist.
        bool expandable = entry.DiskCount > 1
            && !entry.Tier.Equals(GamebaseTier.HardDisk, StringComparison.OrdinalIgnoreCase);

        return !expandable || multiDiskMode == GamebaseMultiDiskMode.AsIs
            ? GamebaseOutputKind.Archive
            : multiDiskMode == GamebaseMultiDiskMode.Unpack
                ? GamebaseOutputKind.Playlist
                : GamebaseOutputKind.EmbeddedPlaylist;
    }

    public static IReadOnlyList<GamebasePlannedFile> BuildPlan(
        IEnumerable<GamebaseEntry> entries,
        GamebaseOutputOptions options)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(options);

        ArgumentException.ThrowIfNullOrWhiteSpace(options.OutputFolder);

        List<GamebasePlannedFile> plan = [];
        HashSet<string> taken = new(StringComparer.OrdinalIgnoreCase);

        foreach (GamebaseEntry entry in entries
            .OrderBy(entry => entry.Tier, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.FileName, StringComparer.OrdinalIgnoreCase))
        {
            string folder = options.PreserveTierFolders
                ? Path.Combine(options.OutputFolder, entry.Tier)
                : options.OutputFolder;

            GamebaseOutputKind kind = ClassifyKind(entry, options.MultiDiskMode);

            string baseName = Path.GetFileNameWithoutExtension(entry.FileName);

            // An embedded playlist keeps one flat zip per game, so the destination is the archive itself. An
            // unpacked game needs a folder of its own: RetroArch resolves an .m3u against the playlist's own
            // folder, so the images have to sit beside it, and loose images from every game in one tier would
            // collide on names like "disk1.st".
            string destination = kind == GamebaseOutputKind.Playlist
                ? Path.Combine(folder, baseName, baseName + ".m3u")
                : Path.Combine(folder, baseName + Path.GetExtension(entry.FileName));
            bool renamed = false;

            if (!taken.Add(destination))
            {
                // Two games in the same tier share a filename. Keep both by numbering the later one.
                for (int suffix = 2; ; suffix++)
                {
                    string candidate = baseName + " (" + suffix.ToString(CultureInfo.InvariantCulture) + ")";
                    destination = kind == GamebaseOutputKind.Playlist
                        ? Path.Combine(folder, candidate, candidate + ".m3u")
                        : Path.Combine(folder, candidate + Path.GetExtension(entry.FileName));

                    if (taken.Add(destination))
                    {
                        renamed = true;
                        break;
                    }
                }
            }

            plan.Add(new GamebasePlannedFile(entry, destination, renamed, kind));
        }

        return plan;
    }

    public static GamebaseOutputResult Write(
        IEnumerable<GamebaseEntry> entries,
        GamebaseOutputOptions options,
        IProgress<GamebaseOutputProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(options);

        IReadOnlyList<GamebasePlannedFile> plan = BuildPlan(entries, options);
        Directory.CreateDirectory(options.OutputFolder);

        List<GamebaseOutputFile> files = [];
        long bytesWritten = 0;
        int processed = 0;

        foreach (GamebasePlannedFile planned in plan)
        {
            cancellationToken.ThrowIfCancellationRequested();
            processed++;
            progress?.Report(new GamebaseOutputProgress(processed, plan.Count, planned.Entry.FileName));

            GamebaseOutputFile outcome = planned.Kind switch
            {
                GamebaseOutputKind.Playlist => WritePlaylist(planned, options),
                GamebaseOutputKind.EmbeddedPlaylist => WriteEmbeddedPlaylist(planned, options),
                _ => WriteArchive(planned, options),
            };

            if (outcome.Outcome == GamebaseWriteOutcome.Written)
            {
                bytesWritten += planned.Entry.Size;
            }

            files.Add(outcome);
        }

        string? manifestPath = options.WriteManifest
            ? Path.Combine(options.OutputFolder, ManifestFileName)
            : null;

        GamebaseOutputResult result = new()
        {
            OutputFolder = options.OutputFolder,
            Mode = options.Mode,
            Files = files,
            BytesWritten = bytesWritten,
            ManifestPath = manifestPath,
        };

        if (manifestPath is not null)
        {
            GamebaseManifestWriter.Write(manifestPath, result);
        }

        return result;
    }

    private static GamebaseOutputFile WriteArchive(GamebasePlannedFile planned, GamebaseOutputOptions options)
    {
        GamebaseEntry entry = planned.Entry;

        try
        {
            if (!File.Exists(entry.FullPath))
            {
                return Failed(planned, "Source file is missing.");
            }

            EnsureDirectory(planned.DestinationPath);

            if (!options.Overwrite && IsAlreadyPresent(entry, planned.DestinationPath))
            {
                return new GamebaseOutputFile(entry, planned.DestinationPath, GamebaseWriteOutcome.AlreadyPresent, planned.Kind);
            }

            DeleteIfPresent(planned.DestinationPath);

            switch (options.Mode)
            {
                case GamebaseOutputMode.HardLink:
                    if (!OperatingSystem.IsWindows())
                    {
                        return Failed(planned, "Hard links are only supported on Windows.");
                    }

                    HardLink.Create(planned.DestinationPath, entry.FullPath);
                    break;

                case GamebaseOutputMode.Move:
                    File.Copy(entry.FullPath, planned.DestinationPath, overwrite: true);
                    if (!HashesMatch(entry.FullPath, planned.DestinationPath))
                    {
                        return Failed(planned, "Copy verification failed, so the source was left in place.");
                    }

                    DeleteSource(entry.FullPath);
                    break;

                case GamebaseOutputMode.CopyAndVerify:
                    File.Copy(entry.FullPath, planned.DestinationPath, overwrite: true);
                    if (!HashesMatch(entry.FullPath, planned.DestinationPath))
                    {
                        return Failed(planned, "Copy verification failed.");
                    }

                    break;

                default:
                    File.Copy(entry.FullPath, planned.DestinationPath, overwrite: true);
                    break;
            }

            return new GamebaseOutputFile(entry, planned.DestinationPath, GamebaseWriteOutcome.Written, planned.Kind);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return Failed(planned, exception.Message);
        }
    }

    private static GamebaseOutputFile WritePlaylist(GamebasePlannedFile planned, GamebaseOutputOptions options)
    {
        GamebaseEntry entry = planned.Entry;
        string imagesFolder = Path.GetDirectoryName(planned.DestinationPath) ?? options.OutputFolder;

        try
        {
            if (!File.Exists(entry.FullPath))
            {
                return Failed(planned, "Source file is missing.");
            }

            EnsureDirectory(planned.DestinationPath);

            if (!options.Overwrite
                && File.Exists(planned.DestinationPath)
                && Directory.Exists(imagesFolder)
                && Directory.EnumerateFiles(imagesFolder).Any())
            {
                return new GamebaseOutputFile(entry, planned.DestinationPath, GamebaseWriteOutcome.AlreadyPresent, planned.Kind);
            }

            List<string> images = ExtractDiskImages(entry.FullPath, imagesFolder, options.Overwrite);
            if (images.Count == 0)
            {
                return Failed(planned, "The archive holds no disk images.");
            }

            File.WriteAllLines(planned.DestinationPath, images, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            if (options.Mode == GamebaseOutputMode.Move)
            {
                DeleteSource(entry.FullPath);
            }

            return new GamebaseOutputFile(entry, planned.DestinationPath, GamebaseWriteOutcome.Written, planned.Kind);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return Failed(planned, exception.Message);
        }
    }

    private static List<string> ExtractDiskImages(string zipPath, string imagesFolder, bool overwrite)
    {
        Directory.CreateDirectory(imagesFolder);

        using ZipArchive archive = ZipFile.OpenRead(zipPath);

        List<string> written = [];
        foreach (ZipArchiveEntry image in GetOrderedDiskImages(archive))
        {
            string destination = Path.Combine(imagesFolder, image.Name);
            if (overwrite || !File.Exists(destination))
            {
                image.ExtractToFile(destination, overwrite: true);
            }

            written.Add(image.Name);
        }

        return written;
    }

    /// <summary>
    /// Rewrite the archive with an <c>.m3u</c> as its last member, so LaunchBox's "unzip ROMs before
    /// launching" extracts a playlist that sits beside the disks it names.
    /// </summary>
    /// <remarks>
    /// The playlist goes in last on purpose. RetroArch picks the first archive member whose extension the core
    /// accepts, and the Hatari core accepts <c>m3u</c>, so a playlist listed first would be handed to the core
    /// by a front end that does not unzip - and it would fail, because the disks are still inside the archive.
    /// Listed last, that case is unchanged and still boots disk one.
    /// </remarks>
    private static GamebaseOutputFile WriteEmbeddedPlaylist(GamebasePlannedFile planned, GamebaseOutputOptions options)
    {
        GamebaseEntry entry = planned.Entry;
        string playlistName = Path.GetFileNameWithoutExtension(planned.DestinationPath) + ".m3u";
        string temporary = planned.DestinationPath + ".tmp";

        try
        {
            if (!File.Exists(entry.FullPath))
            {
                return Failed(planned, "Source file is missing.");
            }

            EnsureDirectory(planned.DestinationPath);

            if (!options.Overwrite && HasEmbeddedPlaylist(planned.DestinationPath, playlistName))
            {
                return new GamebaseOutputFile(entry, planned.DestinationPath, GamebaseWriteOutcome.AlreadyPresent, planned.Kind);
            }

            List<string> images;
            using (ZipArchive source = ZipFile.OpenRead(entry.FullPath))
            {
                images = [.. GetOrderedDiskImages(source).Select(image => image.Name)];
            }

            if (images.Count == 0)
            {
                return Failed(planned, "The archive holds no disk images.");
            }

            DeleteIfPresent(temporary);

            using (ZipArchive source = ZipFile.OpenRead(entry.FullPath))
            using (ZipArchive destination = ZipFile.Open(temporary, ZipArchiveMode.Create))
            {
                foreach (ZipArchiveEntry member in source.Entries)
                {
                    // A playlist already in the source would end up in the middle of the archive.
                    if (member.FullName.EndsWith(".m3u", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    ZipArchiveEntry copy = destination.CreateEntry(member.FullName, CompressionLevel.Optimal);
                    copy.LastWriteTime = member.LastWriteTime;

                    using Stream from = member.Open();
                    using Stream to = copy.Open();
                    from.CopyTo(to);
                }

                ZipArchiveEntry playlist = destination.CreateEntry(playlistName, CompressionLevel.Optimal);
                using (StreamWriter writer = new(playlist.Open(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
                {
                    foreach (string image in images)
                    {
                        writer.WriteLine(image);
                    }
                }
            }

            DeleteIfPresent(planned.DestinationPath);
            File.Move(temporary, planned.DestinationPath);

            if (!HasEmbeddedPlaylist(planned.DestinationPath, playlistName))
            {
                return Failed(planned, "The written archive does not contain the playlist.");
            }

            if (options.Mode == GamebaseOutputMode.Move)
            {
                DeleteSource(entry.FullPath);
            }

            return new GamebaseOutputFile(entry, planned.DestinationPath, GamebaseWriteOutcome.Written, planned.Kind);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return Failed(planned, exception.Message);
        }
        finally
        {
            DeleteIfPresent(temporary);
        }
    }

    private static bool HasEmbeddedPlaylist(string zipPath, string playlistName)
    {
        if (!File.Exists(zipPath))
        {
            return false;
        }

        try
        {
            using ZipArchive archive = ZipFile.OpenRead(zipPath);
            return archive.Entries.Any(entry =>
                entry.FullName.Equals(playlistName, StringComparison.OrdinalIgnoreCase));
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    private static List<ZipArchiveEntry> GetOrderedDiskImages(ZipArchive archive) =>
        [.. GamebaseArchiveMembers
            .GetDiskImages(archive)
            .OrderBy(GetDiskNumber)
            .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)];

    private static int GetDiskNumber(ZipArchiveEntry entry)
    {
        System.Text.RegularExpressions.Match match = DiskNumberPattern.Match(entry.Name);
        return match.Success && int.TryParse(match.Groups[1].Value, CultureInfo.InvariantCulture, out int number)
            ? number
            : 0;
    }

    private static GamebaseOutputFile Failed(GamebasePlannedFile planned, string error) =>
        new(planned.Entry, planned.DestinationPath, GamebaseWriteOutcome.Failed, planned.Kind, error);

    private static void EnsureDirectory(string path)
    {
        string? directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    private static void DeleteIfPresent(string path)
    {
        if (File.Exists(path))
        {
            File.SetAttributes(path, FileAttributes.Normal);
            File.Delete(path);
        }
    }

    private static void DeleteSource(string path)
    {
        File.SetAttributes(path, FileAttributes.Normal);
        File.Delete(path);
    }

    /// <summary>
    /// A file of the same size is assumed to be the same archive. GamebaseST zips are never rewritten, so a
    /// size match is enough to make a repeat run a no-op without hashing thousands of archives.
    /// </summary>
    private static bool IsAlreadyPresent(GamebaseEntry entry, string destinationPath) =>
        File.Exists(destinationPath) && new FileInfo(destinationPath).Length == entry.Size;

    private static bool HashesMatch(string leftPath, string rightPath) =>
        CryptographicOperations.FixedTimeEquals(Hash(leftPath), Hash(rightPath));

    private static byte[] Hash(string path)
    {
        using FileStream stream = File.OpenRead(path);
        return SHA256.HashData(stream);
    }
}