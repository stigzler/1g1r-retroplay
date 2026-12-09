namespace _1g1r_retroplay.Core.WHDLoad.Tags;

/// <summary>
/// The category values a single filename tag contributes.
/// </summary>
public sealed class TagClassification
{
    public TagClassification(string tag, IReadOnlyList<TagAssignment> assignments)
    {
        ArgumentNullException.ThrowIfNull(tag);
        ArgumentNullException.ThrowIfNull(assignments);

        Tag = tag;
        Assignments = assignments;
    }

    public string Tag { get; }

    public IReadOnlyList<TagAssignment> Assignments { get; }
}
