namespace _1g1r_retroplay.Core.WHDLoad.Models;

/// <summary>
/// The decomposed parts of a WHDLoad archive filename.
/// </summary>
public sealed class WHDLoadFileParts
{
    public WHDLoadFileParts(string title, string version, IReadOnlyList<string> tags, IReadOnlyList<string> ids)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        ArgumentNullException.ThrowIfNull(tags);
        ArgumentNullException.ThrowIfNull(ids);

        Title = title;
        Version = version;
        Tags = tags;
        Ids = ids;
    }

    public string Title { get; }

    public string Version { get; }

    public IReadOnlyList<string> Tags { get; }

    public IReadOnlyList<string> Ids { get; }
}
