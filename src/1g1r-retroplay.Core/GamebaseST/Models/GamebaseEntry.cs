using _1g1r_retroplay.Core.GamebaseST.Tags;
using _1g1r_retroplay.Core.WHDLoad.Models;

namespace _1g1r_retroplay.Core.GamebaseST.Models;

/// <summary>
/// One <c>.zip</c> in a GamebaseST collection: its parsed filename plus what the archive on disk contains.
/// </summary>
public sealed class GamebaseEntry
{
    private readonly Dictionary<string, IReadOnlyList<string>> categoryValues;

    public GamebaseEntry(
        GamebaseFileNameParts parts,
        string fullPath,
        string tier,
        int diskCount,
        long size)
    {
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(tier);

        Parts = parts;
        FullPath = fullPath;
        Tier = tier;
        DiskCount = Math.Max(diskCount, 1);
        Size = size;

        Dictionary<string, IReadOnlyList<string>> values = new(parts.CategoryValues, StringComparer.OrdinalIgnoreCase);

        // The folder wins over any "(HD)" hint in the name, because a few archives sit in the wrong folder.
        values[GamebaseTagCategories.Tier] = [tier];
        categoryValues = values;
    }

    public GamebaseFileNameParts Parts { get; }

    public string FullPath { get; }

    /// <summary>One of <see cref="GamebaseTier"/>.</summary>
    public string Tier { get; }

    /// <summary>Number of disk images in the archive. Always at least one.</summary>
    public int DiskCount { get; }

    public long Size { get; }

    public string FileName => Parts.FileName;

    public string Title => Parts.Title;

    public string BaseGroupKey => Parts.BaseGroupKey;

    public int? Year => Parts.Year;

    public string Version => Parts.Version;

    public ParsedVersion ParsedVersion => Parts.ParsedVersion;

    public IReadOnlyList<GamebaseTag> Tags => Parts.Tags;

    public IReadOnlyList<string> IdentityTags => Parts.IdentityTags;

    public IReadOnlyList<string> UnrecognisedTags => Parts.UnrecognisedTags;

    public bool IsDemoOrPreview => Parts.IsDemoOrPreview;

    public string? Publisher => Parts.Publisher;

    public IReadOnlyDictionary<string, IReadOnlyList<string>> CategoryValues => categoryValues;

    public IReadOnlyList<string> GetValues(string categoryKey) =>
        categoryValues.TryGetValue(categoryKey, out IReadOnlyList<string>? values) ? values : [];

    public string? GetValue(string categoryKey)
    {
        IReadOnlyList<string> values = GetValues(categoryKey);
        return values.Count > 0 ? values[0] : null;
    }

    public bool HasValue(string categoryKey, string value) =>
        GetValues(categoryKey).Any(candidate => string.Equals(candidate, value, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The grouping key. Publishers are normally ignored because the same game was re-released under many
    /// labels, but the collection does contain publisher-only variants, so the user can opt in.
    /// </summary>
    public string GetGroupKey(bool treatPublisherAsIdentity)
    {
        if (!treatPublisherAsIdentity || Publisher is null)
        {
            return BaseGroupKey;
        }

        return BaseGroupKey + "|pub:" + TitleNormalizer.Normalize(Publisher);
    }

    public override string ToString() => $"{Tier}/{FileName}";
}
