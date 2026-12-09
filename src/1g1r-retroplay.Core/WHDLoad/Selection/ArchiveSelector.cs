using _1g1r_retroplay.Core.WHDLoad.Models;
using _1g1r_retroplay.Core.WHDLoad.Tags;

namespace _1g1r_retroplay.Core.WHDLoad.Selection;

/// <summary>
/// Applies retool-style ordered priorities to pick one archive per game.
/// </summary>
public static class ArchiveSelector
{
    public static SelectionResult Select(IReadOnlyCollection<WHDLoadArchive> archives, SelectionCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(archives);
        ArgumentNullException.ThrowIfNull(criteria);
        ArgumentNullException.ThrowIfNull(criteria.Priorities);

        List<SelectionGroup> groups = archives
            .GroupBy(archive => archive.GroupKey, StringComparer.Ordinal)
            .Select(group => new SelectionGroup(
                group.Key,
                group.Select(archive => archive.Title).OrderBy(title => title, StringComparer.OrdinalIgnoreCase).First(),
                group.OrderBy(archive => archive.FileName, StringComparer.OrdinalIgnoreCase).ToList()))
            .OrderBy(group => group.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .ToList();

        List<WHDLoadArchive> selected = [];
        foreach (SelectionGroup group in groups)
        {
            IEnumerable<WHDLoadArchive> eligible = group.Archives.Where(archive => !IsFilteredOut(archive, criteria));
            if (criteria.OnePerGroup)
            {
                WHDLoadArchive? winner = SelectWinner(eligible, criteria);
                if (winner is not null)
                {
                    selected.Add(winner);
                }
            }
            else
            {
                selected.AddRange(eligible.OrderBy(
                    archive => archive,
                    Comparer<WHDLoadArchive>.Create((left, right) => Compare(left, right, criteria))));
            }
        }

        return new SelectionResult(groups, selected);
    }

    public static bool IsFilteredOut(WHDLoadArchive archive, SelectionCriteria criteria) =>
        GetExclusionReason(archive, criteria) != ExclusionReason.None;

    /// <summary>
    /// Returns why <paramref name="archive"/> is dropped before ranking, or
    /// <see cref="ExclusionReason.None"/> when it is eligible.
    /// </summary>
    public static ExclusionReason GetExclusionReason(WHDLoadArchive archive, SelectionCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(archive);
        ArgumentNullException.ThrowIfNull(criteria);

        if (criteria.ExcludeDemos
            && (TitleNormalizer.IsDemoOrPreview(archive.Title)
                || archive.HasCategoryValue(TagCategories.Edition, "Preview")))
        {
            return ExclusionReason.DemoOrPreview;
        }

        return criteria.ExcludeNonEnglish && !HasEnglish(archive)
            ? ExclusionReason.NonEnglish
            : ExclusionReason.None;
    }

    private static bool HasEnglish(WHDLoadArchive archive) =>
        !archive.CategoryValues.TryGetValue(TagCategories.Language, out IReadOnlyList<string>? languages)
        || languages.Count == 0
        || languages.Contains("En", StringComparer.OrdinalIgnoreCase);

    public static int Compare(WHDLoadArchive left, WHDLoadArchive right, SelectionCriteria criteria)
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

        int nameComparison = string.Compare(left.FileName, right.FileName, StringComparison.OrdinalIgnoreCase);
        if (nameComparison != 0)
        {
            return nameComparison;
        }

        return string.Compare(left.FileName, right.FileName, StringComparison.Ordinal);
    }

    /// <summary>
    /// Returns the highest-ranked archive of a single game, or <c>null</c> when there are none.
    /// </summary>
    public static WHDLoadArchive? SelectWinner(IEnumerable<WHDLoadArchive> archives, SelectionCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(archives);
        ArgumentNullException.ThrowIfNull(criteria);

        WHDLoadArchive? winner = null;
        foreach (WHDLoadArchive archive in archives)
        {
            if (winner is null || Compare(archive, winner, criteria) < 0)
            {
                winner = archive;
            }
        }

        return winner;
    }

    /// <summary>
    /// Explains why <paramref name="better"/> outranks <paramref name="worse"/>, using the same
    /// comparisons as <see cref="Compare"/> so the wording always matches the actual decision.
    /// </summary>
    public static string ExplainPreference(WHDLoadArchive better, WHDLoadArchive worse, SelectionCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(better);
        ArgumentNullException.ThrowIfNull(worse);
        ArgumentNullException.ThrowIfNull(criteria);
        ArgumentNullException.ThrowIfNull(criteria.Priorities);

        foreach (KeyValuePair<string, IReadOnlyList<string>> priority in criteria.Priorities)
        {
            if (priority.Key.Equals(TagCategories.Version, StringComparison.OrdinalIgnoreCase))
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

        return "Filename order";
    }

    private static string DescribeCategory(string categoryKey) =>
        TagCategories.AllCategories
            .FirstOrDefault(category => category.Key.Equals(categoryKey, StringComparison.OrdinalIgnoreCase))
            ?.DisplayName
        ?? categoryKey;

    private static string DescribeCategoryValue(
        WHDLoadArchive archive,
        string categoryKey,
        IReadOnlyList<string> orderedValues)
    {
        if (!archive.CategoryValues.TryGetValue(categoryKey, out IReadOnlyList<string>? values) || values.Count == 0)
        {
            return TagCategories.NoTag;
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

    private static string DescribeReleaseState(WHDLoadArchive archive) =>
        archive.ParsedVersion.IsPreRelease ? "pre-release" : "release";

    private static string DescribeVersion(WHDLoadArchive archive) =>
        string.IsNullOrWhiteSpace(archive.Version) ? "no version" : archive.Version;

    private static int CompareCategory(
        WHDLoadArchive left,
        WHDLoadArchive right,
        string categoryKey,
        IReadOnlyList<string> orderedValues)
    {
        if (categoryKey.Equals(TagCategories.Version, StringComparison.OrdinalIgnoreCase))
        {
            return GetVersionRank(left, orderedValues).CompareTo(GetVersionRank(right, orderedValues));
        }

        if (!left.CategoryValues.TryGetValue(categoryKey, out IReadOnlyList<string>? leftValues))
        {
            leftValues = [];
        }

        if (!right.CategoryValues.TryGetValue(categoryKey, out IReadOnlyList<string>? rightValues))
        {
            rightValues = [];
        }

        int leftRank = GetRank(leftValues, orderedValues);
        int rightRank = GetRank(rightValues, orderedValues);
        return leftRank.CompareTo(rightRank);
    }

    private static int GetRank(IReadOnlyList<string> values, IReadOnlyList<string> orderedValues)
    {
        for (int index = 0; index < orderedValues.Count; index++)
        {
            string candidate = orderedValues[index];
            if (string.Equals(candidate, TagCategories.NoTag, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (values.Any(value => string.Equals(value, candidate, StringComparison.OrdinalIgnoreCase)))
            {
                return index;
            }
        }

        // An archive with no value at all lands on the "(no tag)" entry wherever the user put it; one
        // that carries values the list does not mention still ranks last.
        int noTagRank = IndexOfValue(orderedValues, TagCategories.NoTag);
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

    private static int GetVersionRank(WHDLoadArchive archive, IReadOnlyList<string> orderedValues)
    {
        for (int index = 0; index < orderedValues.Count; index++)
        {
            string candidate = orderedValues[index];
            if (string.Equals(candidate, "Release", StringComparison.OrdinalIgnoreCase) && !archive.ParsedVersion.IsPreRelease)
            {
                return index;
            }

            if (string.Equals(candidate, "PreRelease", StringComparison.OrdinalIgnoreCase) && archive.ParsedVersion.IsPreRelease)
            {
                return index;
            }
        }

        return orderedValues.Count;
    }
}
