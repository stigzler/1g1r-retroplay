using _1g1r_retroplay.Core.GamebaseST.Models;

namespace _1g1r_retroplay.Core.GamebaseST.Selection;

/// <summary>
/// One game: every archive that shares its identity key and, where the years agree, its release year.
/// </summary>
public sealed class GamebaseGroup
{
    public required string Key { get; init; }

    public required string Title { get; init; }

    public required IReadOnlyList<GamebaseEntry> Entries { get; init; }

    public int? Year { get; init; }

    /// <summary>
    /// Set when one key produced more than one year and some archives had no year at all, so they could not
    /// be attributed to a year group.
    /// </summary>
    public bool HasYearAmbiguity { get; init; }

    public GamebaseEntry? Selected { get; init; }

    /// <summary>Every tag in the group that the profile did not recognise.</summary>
    public IReadOnlyList<string> UnrecognisedTags { get; init; } = [];

    /// <summary>True when the group deserves a human look before the output is trusted.</summary>
    public bool NeedsReview => UnrecognisedTags.Count > 0 || HasYearAmbiguity;
}
