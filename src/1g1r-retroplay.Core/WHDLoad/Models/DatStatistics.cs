namespace _1g1r_retroplay.Core.WHDLoad.Models;

/// <summary>
/// Summary counts and the harvested tag catalogue for a parsed DAT.
/// </summary>
public sealed class DatStatistics
{
    public DatStatistics(
        int archiveCount,
        int groupCount,
        int unparsedFileNameCount,
        IReadOnlyList<TagStatistics> tagStatistics,
        IReadOnlyList<string> unclassifiedTags)
    {
        ArgumentNullException.ThrowIfNull(tagStatistics);
        ArgumentNullException.ThrowIfNull(unclassifiedTags);

        ArchiveCount = archiveCount;
        GroupCount = groupCount;
        UnparsedFileNameCount = unparsedFileNameCount;
        TagStatistics = tagStatistics;
        UnclassifiedTags = unclassifiedTags;
    }

    public int ArchiveCount { get; }

    public int GroupCount { get; }

    public int UnparsedFileNameCount { get; }

    public IReadOnlyList<TagStatistics> TagStatistics { get; }

    public IReadOnlyList<string> UnclassifiedTags { get; }
}
