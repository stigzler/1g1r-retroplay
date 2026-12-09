using _1g1r_retroplay.Core.WHDLoad.Tags;

namespace _1g1r_retroplay.Core.WHDLoad.Selection;

/// <summary>
/// The user's ordered priorities and output options for building a 1G1R list.
/// </summary>
public sealed record SelectionCriteria
{
    public required IReadOnlyDictionary<string, IReadOnlyList<string>> Priorities { get; init; }

    public bool OnePerGroup { get; init; } = true;

    public bool ExcludeDemos { get; init; } = true;

    public bool ExcludeNonEnglish { get; init; } = true;

    public bool PreferLatestVersion { get; init; } = true;

    public static SelectionCriteria Default { get; } = new()
    {
        Priorities = TagCategories.PriorityCategories.ToDictionary(
            category => category.Key,
            category => category.DefaultValues,
            StringComparer.OrdinalIgnoreCase),
    };
}
