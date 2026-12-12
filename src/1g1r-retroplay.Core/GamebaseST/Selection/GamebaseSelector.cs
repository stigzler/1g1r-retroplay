using _1g1r_retroplay.Core.GamebaseST.Models;
using _1g1r_retroplay.Core.GamebaseST.Tags;
using _1g1r_retroplay.Core.WHDLoad.Selection;

namespace _1g1r_retroplay.Core.GamebaseST.Selection;

/// <summary>
/// Applies retool-style ordered priorities to pick one archive per Atari ST game.
/// </summary>
/// <remarks>
/// Grouping happens in two steps. The identity key merges archives that differ only in release noise, then
/// the release year splits the key, because the same title was often reused by unrelated games
/// (<c>Hunt for Red October, The</c> in 1987 and again in 1990). A year is only allowed to split when both
/// sides have one, so an undated archive still joins its dated siblings.
/// </remarks>
public static class GamebaseSelector
{
    public static GamebaseSelectionResult Select(
        IReadOnlyCollection<GamebaseEntry> entries,
        GamebaseSelectionCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(criteria);
        ArgumentNullException.ThrowIfNull(criteria.Priorities);

        List<GamebaseGroup> groups = BuildGroups(entries, criteria);

        List<GamebaseEntry> selected = [];
        List<GamebaseEntry> excluded = [];
        List<GamebaseGroup> resolved = [];

        foreach (GamebaseGroup group in groups)
        {
            List<GamebaseEntry> eligible = [];
            foreach (GamebaseEntry entry in group.Entries)
            {
                if (IsFilteredOut(entry, criteria))
                {
                    excluded.Add(entry);
                }
                else
                {
                    eligible.Add(entry);
                }
            }

            GamebaseEntry? winner = criteria.OnePerGroup
                ? SelectWinner(eligible, criteria)
                : null;

            if (criteria.OnePerGroup)
            {
                if (winner is not null)
                {
                    selected.Add(winner);
                }
            }
            else
            {
                selected.AddRange(eligible.OrderBy(
                    entry => entry,
                    Comparer<GamebaseEntry>.Create((left, right) => Compare(left, right, criteria))));
            }

            resolved.Add(new GamebaseGroup
            {
                Key = group.Key,
                Title = group.Title,
                Entries = group.Entries,
                Year = group.Year,
                HasYearAmbiguity = group.HasYearAmbiguity,
                Selected = winner,
                UnrecognisedTags = group.UnrecognisedTags,
            });
        }

        return new GamebaseSelectionResult
        {
            Groups = resolved,
            Selected = selected,
            Excluded = excluded,
        };
    }

    /// <summary>
    /// Builds the identity groups without ranking anything, so the report can show single-release games too.
    /// </summary>
    public static List<GamebaseGroup> BuildGroups(
        IReadOnlyCollection<GamebaseEntry> entries,
        GamebaseSelectionCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(criteria);

        List<GamebaseGroup> groups = [];

        foreach (IGrouping<string, GamebaseEntry> keyGroup in entries
            .GroupBy(entry => entry.GetGroupKey(criteria.TreatPublisherAsIdentity), StringComparer.Ordinal))
        {
            List<IGrouping<int, GamebaseEntry>> dated = keyGroup
                .Where(entry => entry.Year.HasValue)
                .GroupBy(entry => entry.Year!.Value)
                .ToList();

            List<GamebaseEntry> undated = keyGroup.Where(entry => !entry.Year.HasValue).ToList();

            if (dated.Count <= 1)
            {
                List<GamebaseEntry> all = [.. keyGroup];
                groups.Add(CreateGroup(
                    keyGroup.Key,
                    all,
                    dated.Count == 1 ? dated[0].Key : null,
                    hasYearAmbiguity: false));
                continue;
            }

            foreach (IGrouping<int, GamebaseEntry> year in dated)
            {
                groups.Add(CreateGroup(
                    $"{keyGroup.Key}#{year.Key}",
                    [.. year],
                    year.Key,
                    hasYearAmbiguity: false));
            }

            if (undated.Count > 0)
            {
                // The same key carries several years, so an undated archive cannot be attributed safely.
                groups.Add(CreateGroup(
                    $"{keyGroup.Key}#unknown",
                    undated,
                    null,
                    hasYearAmbiguity: true));
            }
        }

        return groups
            .OrderBy(group => group.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .ToList();
    }

    private static GamebaseGroup CreateGroup(
        string key,
        List<GamebaseEntry> entries,
        int? year,
        bool hasYearAmbiguity)
    {
        return new GamebaseGroup
        {
            Key = key,
            Title = entries
                .Select(entry => entry.Title)
                .OrderBy(title => title.Length)
                .ThenBy(title => title, StringComparer.OrdinalIgnoreCase)
                .First(),
            Entries = entries
                .OrderBy(entry => entry.FileName, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            Year = year,
            HasYearAmbiguity = hasYearAmbiguity,
            UnrecognisedTags = entries
                .SelectMany(entry => entry.UnrecognisedTags)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(tag => tag, StringComparer.OrdinalIgnoreCase)
                .ToList(),
        };
    }

    public static bool IsFilteredOut(GamebaseEntry entry, GamebaseSelectionCriteria criteria) =>
        GetExclusionReason(entry, criteria) != ExclusionReason.None;

    public static ExclusionReason GetExclusionReason(GamebaseEntry entry, GamebaseSelectionCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(criteria);

        if (criteria.ExcludeDemos && entry.IsDemoOrPreview)
        {
            return ExclusionReason.DemoOrPreview;
        }

        return criteria.ExcludeNonEnglish && !HasEnglish(entry)
            ? ExclusionReason.NonEnglish
            : ExclusionReason.None;
    }

    private static bool HasEnglish(GamebaseEntry entry)
    {
        IReadOnlyList<string> languages = entry.GetValues(GamebaseTagCategories.Language);
        return languages.Count == 0 || languages.Contains("En", StringComparer.OrdinalIgnoreCase);
    }

    public static int Compare(GamebaseEntry left, GamebaseEntry right, GamebaseSelectionCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        ArgumentNullException.ThrowIfNull(criteria);
        ArgumentNullException.ThrowIfNull(criteria.Priorities);

        if (ReferenceEquals(left, right))
        {
            return 0;
        }

        foreach (KeyValuePair<string, IReadOnlyList<string>> priority in criteria.Priorities)
        {
            int comparison = CompareCategory(left, right, priority.Key, priority.Value);
            if (comparison != 0)
            {
                return comparison;
            }
        }

        if (criteria.PreferLatestVersion)
        {
            int versionComparison = right.ParsedVersion.CompareTo(left.ParsedVersion);
            if (versionComparison != 0)
            {
                return versionComparison;
            }
        }

        if (criteria.PreferFewerDisks)
        {
            int diskComparison = left.DiskCount.CompareTo(right.DiskCount);
            if (diskComparison != 0)
            {
                return diskComparison;
            }
        }

        int nameComparison = string.Compare(left.FileName, right.FileName, StringComparison.OrdinalIgnoreCase);
        if (nameComparison != 0)
        {
            return nameComparison;
        }

        return string.Compare(left.FileName, right.FileName, StringComparison.Ordinal);
    }

    public static GamebaseEntry? SelectWinner(
        IEnumerable<GamebaseEntry> entries,
        GamebaseSelectionCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(criteria);

        GamebaseEntry? winner = null;
        foreach (GamebaseEntry entry in entries)
        {
            if (winner is null || Compare(entry, winner, criteria) < 0)
            {
                winner = entry;
            }
        }

        return winner;
    }

    /// <summary>
    /// Explains why <paramref name="better"/> outranks <paramref name="worse"/>, using the same comparisons
    /// as <see cref="Compare"/> so the wording always matches the decision that was actually made.
    /// </summary>
    public static string ExplainPreference(
        GamebaseEntry better,
        GamebaseEntry worse,
        GamebaseSelectionCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(better);
        ArgumentNullException.ThrowIfNull(worse);
        ArgumentNullException.ThrowIfNull(criteria);
        ArgumentNullException.ThrowIfNull(criteria.Priorities);

        foreach (KeyValuePair<string, IReadOnlyList<string>> priority in criteria.Priorities)
        {
            if (priority.Key.Equals(GamebaseTagCategories.Version, StringComparison.OrdinalIgnoreCase))
            {
                if (GetVersionRank(worse, priority.Value) > GetVersionRank(better, priority.Value))
                {
                    return $"Version: {DescribeReleaseState(better)} beats {DescribeReleaseState(worse)}";
                }

                continue;
            }

            if (CompareCategory(worse, better, priority.Key, priority.Value) > 0)
            {
                return $"{DescribeCategory(priority.Key)}: "
                    + $"{DescribeCategoryValue(better, priority.Key, priority.Value)} beats "
                    + $"{DescribeCategoryValue(worse, priority.Key, priority.Value)}";
            }
        }

        if (criteria.PreferLatestVersion && better.ParsedVersion.CompareTo(worse.ParsedVersion) > 0)
        {
            return $"Version: {DescribeVersion(better)} beats {DescribeVersion(worse)}";
        }

        if (criteria.PreferFewerDisks && better.DiskCount < worse.DiskCount)
        {
            return $"Disk count: {better.DiskCount} beats {worse.DiskCount}";
        }

        return "Filename order";
    }

    private static string DescribeCategory(string categoryKey) =>
        GamebaseTagCategories.AllCategories
            .FirstOrDefault(category => category.Key.Equals(categoryKey, StringComparison.OrdinalIgnoreCase))
            ?.DisplayName
        ?? categoryKey;

    private static string DescribeCategoryValue(
        GamebaseEntry entry,
        string categoryKey,
        IReadOnlyList<string> orderedValues)
    {
        IReadOnlyList<string> values = entry.GetValues(categoryKey);
        if (values.Count == 0)
        {
            return GamebaseTagCategories.NoTag;
        }

        foreach (string candidate in orderedValues)
        {
            if (values.Any(value => string.Equals(value, candidate, StringComparison.OrdinalIgnoreCase)))
            {
                return candidate;
            }
        }

        return string.Join("/", values);
    }

    private static string DescribeReleaseState(GamebaseEntry entry) =>
        entry.ParsedVersion.IsPreRelease ? "pre-release" : "release";

    private static string DescribeVersion(GamebaseEntry entry) =>
        string.IsNullOrWhiteSpace(entry.Version) ? "no version" : entry.Version;

    private static int CompareCategory(
        GamebaseEntry left,
        GamebaseEntry right,
        string categoryKey,
        IReadOnlyList<string> orderedValues)
    {
        if (categoryKey.Equals(GamebaseTagCategories.Version, StringComparison.OrdinalIgnoreCase))
        {
            return GetVersionRank(left, orderedValues).CompareTo(GetVersionRank(right, orderedValues));
        }

        return GetRank(left.GetValues(categoryKey), orderedValues)
            .CompareTo(GetRank(right.GetValues(categoryKey), orderedValues));
    }

    private static int GetRank(IReadOnlyList<string> values, IReadOnlyList<string> orderedValues)
    {
        for (int index = 0; index < orderedValues.Count; index++)
        {
            string candidate = orderedValues[index];
            if (string.Equals(candidate, GamebaseTagCategories.NoTag, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (values.Any(value => string.Equals(value, candidate, StringComparison.OrdinalIgnoreCase)))
            {
                return index;
            }
        }

        int noTagRank = IndexOfValue(orderedValues, GamebaseTagCategories.NoTag);
        return values.Count == 0 && noTagRank >= 0 ? noTagRank : orderedValues.Count;
    }

    private static int IndexOfValue(IReadOnlyList<string> orderedValues, string value)
    {
        for (int index = 0; index < orderedValues.Count; index++)
        {
            if (string.Equals(orderedValues[index], value, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }

    private static int GetVersionRank(GamebaseEntry entry, IReadOnlyList<string> orderedValues)
    {
        for (int index = 0; index < orderedValues.Count; index++)
        {
            string candidate = orderedValues[index];
            if (string.Equals(candidate, "Release", StringComparison.OrdinalIgnoreCase) && !entry.ParsedVersion.IsPreRelease)
            {
                return index;
            }

            if (string.Equals(candidate, "PreRelease", StringComparison.OrdinalIgnoreCase) && entry.ParsedVersion.IsPreRelease)
            {
                return index;
            }
        }

        return orderedValues.Count;
    }
}
