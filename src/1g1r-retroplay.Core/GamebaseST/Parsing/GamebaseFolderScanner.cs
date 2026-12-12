using System.IO.Compression;
using _1g1r_retroplay.Core.GamebaseST.Models;

namespace _1g1r_retroplay.Core.GamebaseST.Parsing;

/// <summary>
/// Walks a GamebaseST <c>Games</c> folder and builds one entry per archive.
/// </summary>
public static class GamebaseFolderScanner
{
    public static GamebaseScanResult Scan(
        string gamesRoot,
        IProgress<GamebaseScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gamesRoot);

        if (!Directory.Exists(gamesRoot))
        {
            throw new DirectoryNotFoundException($"GamebaseST games folder not found: {gamesRoot}");
        }

        List<string> missingTiers = [];
        List<FileInfo> files = [];

        foreach (string tier in GamebaseTier.All)
        {
            string? tierFolder = Directory
                .EnumerateDirectories(gamesRoot)
                .FirstOrDefault(path => string.Equals(Path.GetFileName(path), tier, StringComparison.OrdinalIgnoreCase));

            if (tierFolder is null)
            {
                missingTiers.Add(tier);
                continue;
            }

            files.AddRange(new DirectoryInfo(tierFolder).EnumerateFiles("*.zip", SearchOption.AllDirectories));
        }

        files.Sort((left, right) => string.Compare(left.FullName, right.FullName, StringComparison.OrdinalIgnoreCase));

        List<GamebaseEntry> entries = [];
        List<GamebaseSkippedFile> skipped = [];
        List<string> warnings = [];

        for (int index = 0; index < files.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            FileInfo file = files[index];
            progress?.Report(new GamebaseScanProgress(index + 1, files.Count, file.Name));

            string? tier = ResolveTier(gamesRoot, file.FullName);
            if (tier is null)
            {
                skipped.Add(new GamebaseSkippedFile(file.Name, "Archive is not inside a known tier folder."));
                continue;
            }

            if (!GamebaseFileNameParser.TryParse(file.Name, out GamebaseFileNameParts? parts) || parts is null)
            {
                skipped.Add(new GamebaseSkippedFile(file.Name, "Filename has no usable title."));
                continue;
            }

            (int diskCount, bool isHardDisk) = InspectArchive(file.FullName, tier, warnings);

            // A hard-disk install is a boot floppy plus a nested hard-disk archive. One of them is filed in the
            // ST tier by mistake, and expanding that into a playlist would produce BOOT.st + Harddisk.zip, which
            // is not a game RetroArch can run. Rank it with the other HD installs instead.
            if (isHardDisk)
            {
                tier = GamebaseTier.HardDisk;
                diskCount = 1;
            }

            entries.Add(new GamebaseEntry(parts, file.FullName, tier, diskCount, file.Length));
        }

        progress?.Report(new GamebaseScanProgress(files.Count, files.Count, string.Empty));

        return new GamebaseScanResult
        {
            Entries = entries,
            Skipped = skipped,
            MissingTiers = missingTiers,
            Warnings = warnings,
        };
    }

    private static string? ResolveTier(string gamesRoot, string fullPath)
    {
        string relative = Path.GetRelativePath(gamesRoot, fullPath);
        string? topLevel = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .FirstOrDefault(segment => segment.Length > 0);

        return GamebaseTier.FromFolderName(topLevel);
    }

    /// <summary>
    /// Reads the archive once to learn both how many disk images it holds and whether it is really a hard-disk
    /// install. A hard-disk install is one game however many files it contains, and it always carries a nested
    /// <c>Harddisk.zip</c> next to its boot floppy, so the payload identifies it even when the archive sits in
    /// the wrong tier folder.
    /// </summary>
    private static (int DiskCount, bool IsHardDisk) InspectArchive(string zipPath, string tier, List<string> warnings)
    {
        if (tier == GamebaseTier.HardDisk)
        {
            return (1, true);
        }

        try
        {
            using ZipArchive archive = ZipFile.OpenRead(zipPath);
            bool isHardDisk = false;
            int images = 0;

            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                if (string.Equals(entry.Name, "Harddisk.zip", StringComparison.OrdinalIgnoreCase))
                {
                    isHardDisk = true;
                    continue;
                }

                if (!GamebaseArchiveMembers.IsDiskImage(entry.Name))
                {
                    continue;
                }

                images++;
            }

            return (Math.Max(images, 1), isHardDisk);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            warnings.Add($"{Path.GetFileName(zipPath)}: could not read archive ({ex.Message}). Assuming one disk.");
            return (1, false);
        }
    }
}
