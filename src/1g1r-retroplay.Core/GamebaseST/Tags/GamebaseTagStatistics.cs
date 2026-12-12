using _1g1r_retroplay.Core.GamebaseST.Models;
using _1g1r_retroplay.Core.WHDLoad.Models;

namespace _1g1r_retroplay.Core.GamebaseST.Tags;

/// <summary>
/// What a scan found, in the shape the priority editor needs: how often each value appears per axis, plus the
/// tags nothing recognised.
/// </summary>
public sealed class GamebaseTagStatistics
{
    private GamebaseTagStatistics(
        IReadOnlyList<TagStatistics> tagStatistics,
        IReadOnlyList<string> unrecognisedTags,
        IReadOnlyDictionary<string, int> tierCounts,
        int diskImageCount,
        int multiDiskCount)
    {
        TagStatistics = tagStatistics;
        UnrecognisedTags = unrecognisedTags;
        TierCounts = tierCounts;
        DiskImageCount = diskImageCount;
        MultiDiskCount = multiDiskCount;
    }

    public IReadOnlyList<TagStatistics> TagStatistics { get; }

    /// <summary>Tag text that matched no rule, sorted for stable output.</summary>
    public IReadOnlyList<string> UnrecognisedTags { get; }

    public IReadOnlyDictionary<string, int> TierCounts { get; }

    /// <summary>Total number of disk images across every archive.</summary>
    public int DiskImageCount { get; }

    /// <summary>Number of archives that hold more than one disk image.</summary>
    public int MultiDiskCount { get; }

    public static GamebaseTagStatistics Build(IEnumerable<GamebaseEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        Dictionary<string, Dictionary<string, (int Archives, HashSet<string> Groups)>> counts =
            new(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> tierCounts = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> unrecognised = new(StringComparer.OrdinalIgnoreCase);
        int diskImages = 0;
        int multiDisk = 0;

        foreach (GamebaseEntry entry in entries)
        {
            diskImages += entry.DiskCount;
            if (entry.DiskCount > 1)
            {
                multiDisk++;
            }

            tierCounts[entry.Tier] = tierCounts.TryGetValue(entry.Tier, out int tierCount) ? tierCount + 1 : 1;

            foreach (string tag in entry.UnrecognisedTags)
            {
                unrecognised.Add(tag);
            }

            foreach (KeyValuePair<string, IReadOnlyList<string>> pair in entry.CategoryValues)
            {
                if (!counts.TryGetValue(pair.Key, out Dictionary<string, (int Archives, HashSet<string> Groups)>? values))
                {
                    values = new Dictionary<string, (int Archives, HashSet<string> Groups)>(StringComparer.OrdinalIgnoreCase);
                    counts[pair.Key] = values;
                }

                foreach (string value in pair.Value)
                {
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        continue;
                    }

                    if (values.TryGetValue(value, out (int Archives, HashSet<string> Groups) current))
                    {
                        current.Groups.Add(entry.BaseGroupKey);
                        values[value] = (current.Archives + 1, current.Groups);
                    }
                    else
                    {
                        values[value] = (1, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { entry.BaseGroupKey });
                    }
                }
            }
        }

        List<TagStatistics> statistics = [];
        foreach (KeyValuePair<string, Dictionary<string, (int Archives, HashSet<string> Groups)>> category in counts)
        {
            foreach (KeyValuePair<string, (int Archives, HashSet<string> Groups)> value in category.Value)
            {
                statistics.Add(new TagStatistics(category.Key, value.Key, value.Value.Archives, value.Value.Groups.Count));
            }
        }

        return new GamebaseTagStatistics(
            statistics,
            unrecognised.OrderBy(value => value, StringComparer.OrdinalIgnoreCase).ToList(),
            tierCounts,
            diskImages,
            multiDisk);
    }
}
