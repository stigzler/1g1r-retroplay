using _1g1r_retroplay.Core.GamebaseST.Tags;

namespace _1g1r_retroplay.Core.GamebaseST.Selection;

/// <summary>
/// The user's ordered priorities and output options for building an Atari ST 1G1R list.
/// </summary>
public sealed record GamebaseSelectionCriteria
{
    public required IReadOnlyDictionary<string, IReadOnlyList<string>> Priorities { get; init; }

    public bool OnePerGroup { get; init; } = true;

    public bool ExcludeDemos { get; init; } = true;

    public bool ExcludeNonEnglish { get; init; } = true;

    public bool PreferLatestVersion { get; init; } = true;

    /// <summary>Prefer a single-image build over a multi-disk build of the same game.</summary>
    public bool PreferFewerDisks { get; init; } = true;

    /// <summary>
    /// Treat a differing publisher as a different game. Off by default because the same game was re-released
    /// under many labels, but the collection does contain publisher-only variants such as
    /// <c>Legend</c> and <c>Legend (CRL)</c>.
    /// </summary>
    public bool TreatPublisherAsIdentity { get; init; }

    public static GamebaseSelectionCriteria Default { get; } = new()
    {
        Priorities = GamebaseTagCategories.PriorityCategories.ToDictionary(
            category => category.Key,
            category => category.DefaultValues,
            StringComparer.OrdinalIgnoreCase),
    };
}
