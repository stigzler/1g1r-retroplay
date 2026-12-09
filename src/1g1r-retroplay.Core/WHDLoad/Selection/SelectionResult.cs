using _1g1r_retroplay.Core.WHDLoad.Models;

namespace _1g1r_retroplay.Core.WHDLoad.Selection;

/// <summary>
/// The outcome of applying selection criteria to a DAT.
/// </summary>
public sealed class SelectionResult
{
    public SelectionResult(IReadOnlyList<SelectionGroup> groups, IReadOnlyList<WHDLoadArchive> selected)
    {
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(selected);

        Groups = groups;
        Selected = selected;
    }

    public IReadOnlyList<SelectionGroup> Groups { get; }

    public IReadOnlyList<WHDLoadArchive> Selected { get; }

    public int GroupCount => Groups.Count;

    public int ArchiveCount => Groups.Sum(group => group.Archives.Count);
}
