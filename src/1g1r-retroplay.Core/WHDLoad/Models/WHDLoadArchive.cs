namespace _1g1r_retroplay.Core.WHDLoad.Models;

/// <summary>
/// A single archive from a Retroplay WHDLoad DAT, decomposed into the parts of its filename.
/// </summary>
public sealed class WHDLoadArchive
{
    public required string FileName { get; init; }

    public required string Title { get; init; }

    public required string GroupKey { get; init; }

    public required string Version { get; init; }

    public required ParsedVersion ParsedVersion { get; init; }

    public required IReadOnlyList<string> Tags { get; init; }

    public required IReadOnlyList<string> Ids { get; init; }

    public required IReadOnlyDictionary<string, IReadOnlyList<string>> CategoryValues { get; init; }

    public long? Size { get; init; }

    public string? Crc { get; init; }

    public string? Md5 { get; init; }

    public string? Sha1 { get; init; }

    public string MachineName { get; init; } = string.Empty;

    public bool HasTag(string tag) => Tags.Contains(tag, StringComparer.OrdinalIgnoreCase);

    public bool HasCategoryValue(string categoryKey, string value) =>
        CategoryValues.TryGetValue(categoryKey, out IReadOnlyList<string>? values)
        && values.Contains(value, StringComparer.OrdinalIgnoreCase);
}
