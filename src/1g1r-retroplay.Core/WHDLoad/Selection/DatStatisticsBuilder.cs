using _1g1r_retroplay.Core.WHDLoad.Models;
using _1g1r_retroplay.Core.WHDLoad.Tags;

namespace _1g1r_retroplay.Core.WHDLoad.Selection;

/// <summary>
/// Harvests tag values and counts from a parsed DAT.
/// </summary>
public static class DatStatisticsBuilder
{
    public static DatStatistics Build(IReadOnlyCollection<WHDLoadArchive> archives, int unparsedFileNameCount = 0)
    {
        ArgumentNullException.ThrowIfNull(archives);

        Dictionary<string, TagCounts> counts = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> unclassifiedTags = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> groupKeys = new(StringComparer.Ordinal);

        foreach (WHDLoadArchive archive in archives)
        {
            groupKeys.Add(archive.GroupKey);

            foreach (string tag in archive.Tags)
            {
                if (TagClassifier.Classify(tag).Assignments.Count == 0)
                {
                    unclassifiedTags.Add(tag);
                }
            }

            // The parser has already resolved the implied En, PAL and ECS/OCS values, so the archive's
            // own category values are the single source of truth for what it counts as.
            foreach (KeyValuePair<string, IReadOnlyList<string>> category in archive.CategoryValues)
            {
                foreach (string value in category.Value)
                {
                    AddCount(counts, category.Key, value, archive.GroupKey);
                }
            }

            foreach (TagCategory category in TagCategories.PriorityCategories)
            {
                if (!archive.CategoryValues.ContainsKey(category.Key)
                    && category.DefaultValues.Contains(TagCategories.NoTag, StringComparer.OrdinalIgnoreCase))
                {
                    AddCount(counts, category.Key, TagCategories.NoTag, archive.GroupKey);
                }
            }

            AddCount(
                counts,
                TagCategories.Version,
                archive.ParsedVersion.IsPreRelease ? "PreRelease" : "Release",
                archive.GroupKey);
        }

        List<TagStatistics> statistics = counts
            .Select(pair => new TagStatistics(
                pair.Value.CategoryKey,
                pair.Value.Value,
                pair.Value.ArchiveCount,
                pair.Value.Groups.Count))
            .OrderByDescending(tag => tag.ArchiveCount)
            .ThenBy(tag => tag.Value, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new DatStatistics(
            archives.Count,
            groupKeys.Count,
            unparsedFileNameCount,
            statistics,
            unclassifiedTags.OrderBy(tag => tag, StringComparer.OrdinalIgnoreCase).ToList());
    }

    private static void AddCount(
        Dictionary<string, TagCounts> counts,
        string categoryKey,
        string value,
        string groupKey)
    {
        string key = $"{categoryKey}\u001F{value}";
        if (!counts.TryGetValue(key, out TagCounts? tagCounts))
        {
            tagCounts = new TagCounts(categoryKey, value);
            counts[key] = tagCounts;
        }

        tagCounts.ArchiveCount++;
        tagCounts.Groups.Add(groupKey);
    }

    private sealed class TagCounts(string categoryKey, string value)
    {
        public string CategoryKey { get; } = categoryKey;

        public string Value { get; } = value;

        public int ArchiveCount { get; set; }

        public HashSet<string> Groups { get; } = new(StringComparer.Ordinal);
    }
}
