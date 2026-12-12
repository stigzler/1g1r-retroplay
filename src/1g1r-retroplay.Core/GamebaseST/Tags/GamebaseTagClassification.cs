using _1g1r_retroplay.Core.WHDLoad.Tags;

namespace _1g1r_retroplay.Core.GamebaseST.Tags;

/// <summary>
/// How a single filename tag was classified, and the priority values it contributes.
/// </summary>
public sealed class GamebaseTagClassification
{
    public GamebaseTagClassification(
        string tag,
        GamebaseTagRole role,
        IReadOnlyList<TagAssignment> assignments,
        bool isRecognised)
    {
        ArgumentNullException.ThrowIfNull(tag);
        ArgumentNullException.ThrowIfNull(assignments);

        Tag = tag;
        Role = role;
        Assignments = assignments;
        IsRecognised = isRecognised;
    }

    public string Tag { get; }

    public GamebaseTagRole Role { get; }

    public IReadOnlyList<TagAssignment> Assignments { get; }

    /// <summary>
    /// <see langword="false"/> when the profile did not know the tag and fell back to
    /// <see cref="GamebaseTagRole.Identity"/>. Those groups are listed in the report's review section.
    /// </summary>
    public bool IsRecognised { get; }
}
