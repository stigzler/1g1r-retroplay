using System.IO.Compression;

namespace _1g1r_retroplay.Core.GamebaseST.Parsing;

/// <summary>
/// Decides which members of a GamebaseST archive are disk images and which are not.
/// </summary>
/// <remarks>
/// The scanner counts disks and the output writer extracts them, so both have to agree on this. Keeping the
/// rules in one place stops a member being counted as a disk but then skipped, or vice versa.
/// </remarks>
public static class GamebaseArchiveMembers
{
    /// <summary>
    /// Extensions that are never a disk image. <c>.steembpb</c> is a Steem sidecar written next to an image;
    /// it is 71 bytes and would fail to load if it were handed to the core as a disk.
    /// </summary>
    private static readonly HashSet<string> NonImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".jpg", ".jpeg", ".png", ".gif", ".nfo", ".diz", ".doc", ".pdf", ".url", ".ini", ".steembpb",
    };

    public static bool IsDiskImage(string memberName)
    {
        if (string.IsNullOrWhiteSpace(memberName))
        {
            return false;
        }

        return !NonImageExtensions.Contains(Path.GetExtension(memberName));
    }

    public static IReadOnlyList<ZipArchiveEntry> GetDiskImages(ZipArchive archive)
    {
        ArgumentNullException.ThrowIfNull(archive);

        return archive.Entries
            .Where(entry => entry.Name.Length > 0 && IsDiskImage(entry.Name))
            .ToList();
    }
}
