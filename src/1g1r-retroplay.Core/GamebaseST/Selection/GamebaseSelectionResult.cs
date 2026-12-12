using _1g1r_retroplay.Core.GamebaseST.Models;

namespace _1g1r_retroplay.Core.GamebaseST.Selection;

public sealed class GamebaseSelectionResult
{
    public required IReadOnlyList<GamebaseGroup> Groups { get; init; }

    /// <summary>The archives that make up the 1G1R set.</summary>
    public required IReadOnlyList<GamebaseEntry> Selected { get; init; }

    public required IReadOnlyList<GamebaseEntry> Excluded { get; init; }
}
