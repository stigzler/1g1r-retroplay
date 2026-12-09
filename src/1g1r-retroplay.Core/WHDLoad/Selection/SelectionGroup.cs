using _1g1r_retroplay.Core.WHDLoad.Models;

namespace _1g1r_retroplay.Core.WHDLoad.Selection;

/// <summary>
/// A set of archives that represent the same game.
/// </summary>
public sealed class SelectionGroup
{
    public SelectionGroup(string key, string title, IReadOnlyList<WHDLoadArchive> archives)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(archives);

        Key = key;
        Title = title;
        Archives = archives;
    }

    public string Key { get; }

    public string Title { get; }

    public IReadOnlyList<WHDLoadArchive> Archives { get; }
}
