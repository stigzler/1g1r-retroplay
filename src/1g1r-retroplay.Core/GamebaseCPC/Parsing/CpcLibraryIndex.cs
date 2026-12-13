using _1g1r_retroplay.Core.GamebaseCPC.Models;

namespace _1g1r_retroplay.Core.GamebaseCPC.Parsing;

/// <summary>Reported once per file the scan has read, so a large collection can show progress.</summary>
public sealed record CpcScanProgress(int Scanned);

/// <summary>
/// Every file under the GameBase <c>Games</c> folder, indexed so a database row can be turned into the whole set
/// of files it needs without touching the disk again.
/// </summary>
public sealed class CpcLibraryIndex
{
    /// <summary>Holds flux-level dumps of a handful of disks; never referenced by the database.</summary>
    private const string RawFolder = "RAW";

    private readonly Dictionary<string, List<CpcLibraryFile>> groups;
    private readonly Dictionary<string, CpcLibraryFile> byRelativePath;
    private readonly Dictionary<string, List<CpcLibraryFile>> byFileName;

    private CpcLibraryIndex(
        IReadOnlyList<CpcLibraryFile> files,
        Dictionary<string, List<CpcLibraryFile>> groups,
        Dictionary<string, CpcLibraryFile> byRelativePath,
        Dictionary<string, List<CpcLibraryFile>> byFileName)
    {
        Files = files;
        this.groups = groups;
        this.byRelativePath = byRelativePath;
        this.byFileName = byFileName;
    }

    public IReadOnlyList<CpcLibraryFile> Files { get; }

    /// <summary>Number of distinct multi-part groups; each is the set of parts of one game.</summary>
    public int GroupCount => groups.Count;

    public static CpcLibraryIndex Build(
        string gamesRoot,
        IProgress<CpcScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gamesRoot);

        List<CpcLibraryFile> files = [];
        Dictionary<string, List<CpcLibraryFile>> groups = new(StringComparer.Ordinal);
        Dictionary<string, CpcLibraryFile> byRelativePath = new(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, List<CpcLibraryFile>> byFileName = new(StringComparer.OrdinalIgnoreCase);

        if (!Directory.Exists(gamesRoot))
        {
            return new CpcLibraryIndex(files, groups, byRelativePath, byFileName);
        }

        EnumerationOptions options = new()
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.System,
        };

        int scanned = 0;
        foreach (string path in Directory.EnumerateFiles(gamesRoot, "*", options))
        {
            cancellationToken.ThrowIfCancellationRequested();

            string relative = Path.GetRelativePath(gamesRoot, path);
            if (relative.StartsWith(RawFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!CpcFileNameParser.TryParse(relative, out CpcFileNameParts parts))
            {
                continue;
            }

            long size;
            try
            {
                size = new FileInfo(path).Length;
            }
            catch (IOException)
            {
                continue;
            }

            CpcLibraryFile file = new(parts, path, size);
            files.Add(file);
            byRelativePath[parts.RelativePath] = file;

            if (!byFileName.TryGetValue(parts.FileName, out List<CpcLibraryFile>? sameName))
            {
                sameName = [];
                byFileName[parts.FileName] = sameName;
            }

            sameName.Add(file);

            if (!parts.IsMultiPart)
            {
                continue;
            }

            if (!groups.TryGetValue(parts.GroupKey, out List<CpcLibraryFile>? group))
            {
                group = [];
                groups[parts.GroupKey] = group;
            }

            group.Add(file);

            scanned++;
            if (scanned % 250 == 0)
            {
                progress?.Report(new CpcScanProgress(scanned));
            }
        }

        foreach (List<CpcLibraryFile> group in groups.Values)
        {
            group.Sort((left, right) => left.Parts.CompareTo(right.Parts));
        }

        progress?.Report(new CpcScanProgress(files.Count));

        return new CpcLibraryIndex(files, groups, byRelativePath, byFileName);
    }

    /// <summary>Finds a file by the path the database stores, falling back to a match on the file name alone.</summary>
    public CpcLibraryFile? Find(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return null;
        }

        string normalized = relativePath.Replace('/', '\\').Trim();
        if (byRelativePath.TryGetValue(normalized, out CpcLibraryFile? exact))
        {
            return exact;
        }

        string fileName = Path.GetFileName(normalized);
        if (fileName.Length > 0
            && byFileName.TryGetValue(fileName, out List<CpcLibraryFile>? candidates)
            && candidates.Count == 1)
        {
            return candidates[0];
        }

        return null;
    }

    /// <summary>
    /// Turns a database row into the file it names plus every other part of the same game, extension and media
    /// family. Returns <see langword="null"/> when the named file is not on disk.
    /// </summary>
    public CpcGameSet? Resolve(CpcGame game)
    {
        ArgumentNullException.ThrowIfNull(game);

        CpcLibraryFile? primary = Find(game.Filename);
        if (primary is null)
        {
            return null;
        }

        if (!primary.Parts.IsMultiPart)
        {
            return new CpcGameSet(game, primary, [primary]);
        }

        return groups.TryGetValue(primary.Parts.GroupKey, out List<CpcLibraryFile>? group)
            ? new CpcGameSet(game, primary, CpcGameSet.OrderParts(primary, group))
            : new CpcGameSet(game, primary, [primary]);
    }
}
