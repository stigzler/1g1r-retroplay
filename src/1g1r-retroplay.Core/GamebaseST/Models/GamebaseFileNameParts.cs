using _1g1r_retroplay.Core.GamebaseST.Tags;
using _1g1r_retroplay.Core.WHDLoad.Models;

namespace _1g1r_retroplay.Core.GamebaseST.Models;

/// <summary>
/// Everything a GamebaseST filename tells us, before the archive on disk is inspected.
/// </summary>
public sealed class GamebaseFileNameParts
{
    public required string FileName { get; init; }

    /// <summary>The title with all bracketed groups and any trailing version number removed.</summary>
    public required string Title { get; init; }

    /// <summary>
    /// Title plus identity tags, normalised. Two archives sharing this key are the same game unless their
    /// release years disagree.
    /// </summary>
    public required string BaseGroupKey { get; init; }

    public int? Year { get; init; }

    public required string Version { get; init; }

    public required ParsedVersion ParsedVersion { get; init; }

    public required IReadOnlyList<GamebaseTag> Tags { get; init; }

    /// <summary>The tags that made it into <see cref="BaseGroupKey"/>, for the report.</summary>
    public required IReadOnlyList<string> IdentityTags { get; init; }

    /// <summary>Tags the profile did not recognise, which therefore defaulted to identity.</summary>
    public required IReadOnlyList<string> UnrecognisedTags { get; init; }

    public required IReadOnlyDictionary<string, IReadOnlyList<string>> CategoryValues { get; init; }

    /// <summary>Disk count claimed by the filename, e.g. <c>[2 Disks]</c>. Zero when the name says nothing.</summary>
    public int FileNameDiskCount { get; init; }

    public bool IsDemoOrPreview { get; init; }

    public string? Publisher =>
        CategoryValues.TryGetValue(GamebaseTagCategories.Publisher, out IReadOnlyList<string>? values)
            && values is { Count: > 0 }
            ? values[0]
            : null;
}
