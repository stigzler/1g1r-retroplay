using System.Globalization;
using System.Text;

using _1g1r_retroplay.Core.GamebaseST.Models;
using _1g1r_retroplay.Core.GamebaseST.Tags;
using _1g1r_retroplay.Core.WHDLoad.Selection;

namespace _1g1r_retroplay.Core.GamebaseST.Selection;

/// <summary>
/// Writes the retool-style decision report for an Atari ST 1G1R run: which archive was kept for each game,
/// which lost, and why.
/// </summary>
public static class GamebaseSelectionReportWriter
{
    private const string Separator = "\r\n";

    public static string BuildContent(
        GamebaseSelectionResult result,
        GamebaseSelectionCriteria criteria,
        string? sourceRoot = null,
        DateTimeOffset? generatedAt = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(criteria);
        ArgumentNullException.ThrowIfNull(criteria.Priorities);

        DateTimeOffset stamp = generatedAt ?? DateTimeOffset.Now;

        List<GroupOutcome> multiRelease = [];
        List<GroupOutcome> singleRelease = [];
        List<GamebaseEntry> demoExcludes = [];
        List<GamebaseEntry> nonEnglishExcludes = [];
        List<ExcludedGroup> withoutRelease = [];
        List<GamebaseGroup> needsReview = [];

        foreach (GamebaseGroup group in result.Groups)
        {
            if (group.NeedsReview)
            {
                needsReview.Add(group);
            }

            List<GamebaseEntry> eligible = [];
            int demoCount = 0;
            int nonEnglishCount = 0;
            foreach (GamebaseEntry entry in group.Entries)
            {
                switch (GamebaseSelector.GetExclusionReason(entry, criteria))
                {
                    case ExclusionReason.DemoOrPreview:
                        demoExcludes.Add(entry);
                        demoCount++;
                        break;
                    case ExclusionReason.NonEnglish:
                        nonEnglishExcludes.Add(entry);
                        nonEnglishCount++;
                        break;
                    default:
                        eligible.Add(entry);
                        break;
                }
            }

            if (eligible.Count == 0)
            {
                withoutRelease.Add(new ExcludedGroup(group, demoCount, nonEnglishCount));
                continue;
            }

            List<GamebaseEntry> kept;
            if (criteria.OnePerGroup)
            {
                kept = [GamebaseSelector.SelectWinner(eligible, criteria)!];
            }
            else
            {
                kept = eligible
                    .OrderBy(
                        entry => entry,
                        Comparer<GamebaseEntry>.Create((left, right) => GamebaseSelector.Compare(left, right, criteria)))
                    .ToList();
            }

            List<(GamebaseEntry Entry, string Reason)> dropped = eligible
                .Where(entry => !kept.Contains(entry))
                .Select(entry => (entry, GamebaseSelector.ExplainPreference(kept[0], entry, criteria)))
                .ToList();

            GroupOutcome outcome = new(group, kept, dropped);
            if (kept.Count + dropped.Count > 1)
            {
                multiRelease.Add(outcome);
            }
            else
            {
                singleRelease.Add(outcome);
            }
        }

        StringBuilder builder = new();
        AppendPreamble(
            builder,
            stamp,
            sourceRoot,
            criteria,
            result,
            multiRelease,
            singleRelease,
            demoExcludes,
            nonEnglishExcludes,
            withoutRelease,
            needsReview);

        builder.Append("SECTIONS").Append(Separator);
        builder.Append("========").Append(Separator);
        builder.Append("Search for these section names to jump to that part of the file.").Append(Separator).Append(Separator);
        builder.Append("* NEEDS REVIEW").Append(Separator);
        builder.Append("* GAMES WITH MORE THAN ONE RELEASE").Append(Separator);
        builder.Append("* GAMES WITH A SINGLE RELEASE").Append(Separator);
        builder.Append("* EXCLUDED DEMOS AND PREVIEWS").Append(Separator);
        builder.Append("* EXCLUDED NON-ENGLISH RELEASES").Append(Separator);
        builder.Append("* GAMES WITH NO ELIGIBLE RELEASE").Append(Separator);
        builder.Append("* HARD-DISK INSTALLS").Append(Separator);
        builder.Append("* OUTPUT BY TIER").Append(Separator).Append(Separator).Append(Separator);

        AppendReviewSection(builder, needsReview);

        AppendGroupSection(
            builder,
            "GAMES WITH MORE THAN ONE RELEASE",
            criteria.OnePerGroup
                ? "The `+` line of each game is the archive that was kept; the indented lines lost the comparison."
                : "Every archive of these games was kept, because \"keep one archive per game\" is off.",
            multiRelease);

        AppendGroupSection(
            builder,
            "GAMES WITH A SINGLE RELEASE",
            "Only one release of these games survived the filters, so nothing was compared.",
            singleRelease);

        AppendExcludedSection(
            builder,
            "EXCLUDED DEMOS AND PREVIEWS",
            "These archives were removed because the user excluded demos and previews.",
            demoExcludes);

        AppendExcludedSection(
            builder,
            "EXCLUDED NON-ENGLISH RELEASES",
            "These archives were removed because the user excluded non-English releases.",
            nonEnglishExcludes);

        AppendHeading(
            builder,
            "GAMES WITH NO ELIGIBLE RELEASE",
            "Every release of these games was excluded, so they are missing from the list.");

        if (withoutRelease.Count == 0)
        {
            builder.Append("(none)").Append(Separator);
        }
        else
        {
            foreach (ExcludedGroup excluded in withoutRelease)
            {
                builder.Append("- ").Append(excluded.Group.Title)
                    .Append(" (").Append(DescribeReleaseCount(excluded.Group.Entries.Count))
                    .Append(": ").Append(DescribeCauses(excluded)).Append(')')
                    .Append(Separator);
            }
        }

        builder.Append(Separator).Append(Separator);
        AppendHardDiskSection(builder, result.Selected);
        AppendTierSection(builder, result.Selected);

        return builder.ToString();
    }

    public static void Write(
        string path,
        GamebaseSelectionResult result,
        GamebaseSelectionCriteria criteria,
        string? sourceRoot = null,
        DateTimeOffset? generatedAt = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        File.WriteAllText(
            path,
            BuildContent(result, criteria, sourceRoot, generatedAt),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private static void AppendPreamble(
        StringBuilder builder,
        DateTimeOffset stamp,
        string? sourceRoot,
        GamebaseSelectionCriteria criteria,
        GamebaseSelectionResult result,
        IReadOnlyList<GroupOutcome> multiRelease,
        IReadOnlyList<GroupOutcome> singleRelease,
        IReadOnlyList<GamebaseEntry> demoExcludes,
        IReadOnlyList<GamebaseEntry> nonEnglishExcludes,
        IReadOnlyList<ExcludedGroup> withoutRelease,
        IReadOnlyList<GamebaseGroup> needsReview)
    {
        int kept = multiRelease.Sum(outcome => outcome.Kept.Count) + singleRelease.Sum(outcome => outcome.Kept.Count);
        int lostToPriority = multiRelease.Sum(outcome => outcome.Dropped.Count);
        int archives = result.Selected.Count + result.Excluded.Count;
        int games = multiRelease.Count + singleRelease.Count + withoutRelease.Count;

        builder.Append("1G1R report generated by 1g1r-retroplay on ")
            .Append(stamp.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))
            .Append(Separator);
        builder.Append("Romset standard: GamebaseST (Atari ST)").Append(Separator);
        builder.Append("Source folder: ").Append(string.IsNullOrWhiteSpace(sourceRoot) ? "(unknown)" : sourceRoot).Append(Separator).Append(Separator);

        builder.Append("This file shows which archives have been kept in the output list with a `+`,").Append(Separator);
        builder.Append("and which have been dropped with a `-`. If the `-` is indented, the archive is").Append(Separator);
        builder.Append("another release of the same game as the `+` above it, and the reason it lost is").Append(Separator);
        builder.Append("shown in square brackets.").Append(Separator).Append(Separator);

        builder.Append("Kept ").Append(Format(kept)).Append(" of ").Append(Format(archives))
            .Append(" archives across ").Append(Format(games)).Append(" games:").Append(Separator);
        builder.Append("- ").Append(Format(lostToPriority)).Append(" lost a priority comparison").Append(Separator);
        builder.Append("- ").Append(Format(demoExcludes.Count)).Append(" were demos or previews").Append(Separator);
        builder.Append("- ").Append(Format(nonEnglishExcludes.Count)).Append(" were non-English releases").Append(Separator);
        if (withoutRelease.Count > 0)
        {
            builder.Append("- ").Append(Format(withoutRelease.Count))
                .Append(" games have no release left at all").Append(Separator);
        }

        if (needsReview.Count > 0)
        {
            builder.Append("- ").Append(Format(needsReview.Count))
                .Append(" games carry a tag the profile does not recognise").Append(Separator);
        }

        builder.Append(Separator).Append(Separator);

        builder.Append("SETTINGS").Append(Separator);
        builder.Append("========").Append(Separator);
        builder.Append("Keep one archive per game: ").Append(criteria.OnePerGroup).Append(Separator);
        builder.Append("Exclude demos and previews: ").Append(criteria.ExcludeDemos).Append(Separator);
        builder.Append("Exclude non-English releases: ").Append(criteria.ExcludeNonEnglish).Append(Separator);
        builder.Append("Prefer the latest version on a tie: ").Append(criteria.PreferLatestVersion).Append(Separator);
        builder.Append("Prefer fewer disks on a tie: ").Append(criteria.PreferFewerDisks).Append(Separator);
        builder.Append("Treat publisher as part of the game identity: ").Append(criteria.TreatPublisherAsIdentity).Append(Separator);
        foreach (KeyValuePair<string, IReadOnlyList<string>> priority in criteria.Priorities)
        {
            builder.Append(DescribeCategory(priority.Key)).Append(": ")
                .Append(priority.Value.Count == 0 ? "(no priorities)" : string.Join(" > ", priority.Value))
                .Append(Separator);
        }

        builder.Append(Separator).Append(Separator);
    }

    private static void AppendReviewSection(StringBuilder builder, IReadOnlyList<GamebaseGroup> groups)
    {
        AppendHeading(
            builder,
            "NEEDS REVIEW",
            "These games contain a tag the Atari ST profile does not recognise. An unrecognised tag is treated as "
            + "part of the game's identity, so the archives below were kept apart rather than merged. Check them "
            + "by hand: if the tag is really just release noise, the group should be merged, and if it is not, no "
            + "action is needed.");

        if (groups.Count == 0)
        {
            builder.Append("(none)").Append(Separator).Append(Separator).Append(Separator);
            return;
        }

        foreach (GamebaseGroup group in groups)
        {
            builder.Append(group.Title).Append(Separator);
            builder.Append("  key: ").Append(group.Key).Append(Separator);

            if (group.UnrecognisedTags.Count > 0)
            {
                builder.Append("  unrecognised: ")
                    .Append(string.Join(", ", group.UnrecognisedTags.Select(tag => $"[{tag}]")))
                    .Append(Separator);
            }

            if (group.HasYearAmbiguity)
            {
                builder.Append("  no year on some archives, so they could not be attributed to a year group")
                    .Append(Separator);
            }

            foreach (GamebaseEntry entry in group.Entries)
            {
                builder.Append(entry.FileName).Append("  (").Append(DescribeEntry(entry)).Append(')').Append(Separator);
            }

            builder.Append(Separator);
        }

        builder.Append(Separator);
    }

    private static void AppendGroupSection(
        StringBuilder builder,
        string title,
        string explanation,
        IReadOnlyList<GroupOutcome> outcomes)
    {
        AppendHeading(builder, title, explanation);

        if (outcomes.Count == 0)
        {
            builder.Append("(none)").Append(Separator).Append(Separator).Append(Separator);
            return;
        }

        foreach (GroupOutcome outcome in outcomes)
        {
            foreach (GamebaseEntry entry in outcome.Kept)
            {
                builder.Append("+ ").Append(entry.FileName)
                    .Append("  (").Append(DescribeEntry(entry)).Append(')')
                    .Append(Separator);
            }

            foreach ((GamebaseEntry entry, string reason) in outcome.Dropped)
            {
                builder.Append("  - ").Append(entry.FileName)
                    .Append("  (").Append(DescribeEntry(entry)).Append(')')
                    .Append(" [").Append(reason).Append(']')
                    .Append(Separator);
            }
        }

        builder.Append(Separator).Append(Separator);
    }

    private static void AppendExcludedSection(
        StringBuilder builder,
        string title,
        string explanation,
        IReadOnlyList<GamebaseEntry> entries)
    {
        AppendHeading(builder, title, explanation);

        if (entries.Count == 0)
        {
            builder.Append("(none)").Append(Separator);
        }
        else
        {
            foreach (GamebaseEntry entry in entries.OrderBy(entry => entry.FileName, StringComparer.OrdinalIgnoreCase))
            {
                builder.Append("- ").Append(entry.FileName)
                    .Append("  (").Append(DescribeEntry(entry)).Append(')')
                    .Append(Separator);
            }
        }

        builder.Append(Separator).Append(Separator);
    }

    private static void AppendHardDiskSection(StringBuilder builder, IReadOnlyList<GamebaseEntry> selected)
    {
        List<GamebaseEntry> installs = selected
            .Where(entry => entry.Tier.Equals(GamebaseTier.HardDisk, StringComparison.OrdinalIgnoreCase))
            .OrderBy(entry => entry.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

        AppendHeading(
            builder,
            "HARD-DISK INSTALLS",
            "These games are only available as hard-disk installs: a boot floppy plus a nested Harddisk.zip. "
            + "They are copied unmodified, because the set is the master copy and the archive is what every "
            + "other front end expects. RetroArch's Hatari core cannot mount a host folder from inside an "
            + "archive, so these will not start there until you unpack the Harddisk.zip and point standalone "
            + "Hatari at the folder with --harddisk, or use Steem SSE's GEMDOS hard-drive setting. Every other "
            + "game in the set needs no such step.");

        if (installs.Count == 0)
        {
            builder.Append("(none)").Append(Separator);
        }
        else
        {
            foreach (GamebaseEntry entry in installs)
            {
                builder.Append("- ").Append(entry.FileName).Append(Separator);
            }
        }

        builder.Append(Separator).Append(Separator);
    }

    private static void AppendTierSection(StringBuilder builder, IReadOnlyList<GamebaseEntry> selected)
    {
        AppendHeading(
            builder,
            "OUTPUT BY TIER",
            "How many of the kept archives came from each folder of the source collection.");

        IReadOnlyList<string> tiers = GamebaseTier.All;
        foreach (string tier in tiers)
        {
            int count = selected.Count(entry => entry.Tier.Equals(tier, StringComparison.OrdinalIgnoreCase));
            builder.Append(tier).Append(": ").Append(Format(count)).Append(Separator);
        }

        builder.Append(Separator);
    }

    private static void AppendHeading(StringBuilder builder, string title, string explanation)
    {
        builder.Append(title).Append(Separator);
        builder.Append(new string('=', title.Length)).Append(Separator);
        builder.Append(explanation).Append(Separator).Append(Separator);
    }

    private static string DescribeEntry(GamebaseEntry entry) =>
        $"{entry.Tier}, {DescribeRelease(entry)}, {DescribeDiskCount(entry.DiskCount)}";

    private static string DescribeRelease(GamebaseEntry entry)
    {
        IReadOnlyList<string> release = entry.GetValues(GamebaseTagCategories.Release);
        return release.Count == 0 ? GamebaseTagCategories.NoTag : string.Join("/", release);
    }

    private static string DescribeDiskCount(int count) => count == 1 ? "1 disk" : $"{Format(count)} disks";

    private static string DescribeReleaseCount(int count) =>
        count == 1 ? "1 release" : $"{Format(count)} releases";

    private static string DescribeCauses(ExcludedGroup excluded)
    {
        List<string> parts = [];
        if (excluded.DemoCount > 0)
        {
            parts.Add(excluded.DemoCount == 1 ? "demo" : $"{Format(excluded.DemoCount)} demos");
        }

        if (excluded.NonEnglishCount > 0)
        {
            parts.Add(excluded.NonEnglishCount == 1 ? "non-English" : $"{Format(excluded.NonEnglishCount)} non-English");
        }

        return string.Join(", ", parts);
    }

    private static string DescribeCategory(string categoryKey) =>
        GamebaseTagCategories.AllCategories
            .FirstOrDefault(category => category.Key.Equals(categoryKey, StringComparison.OrdinalIgnoreCase))
            ?.DisplayName
        ?? categoryKey;

    private static string Format(int value) => value.ToString("N0", CultureInfo.InvariantCulture);

    private sealed record GroupOutcome(
        GamebaseGroup Group,
        IReadOnlyList<GamebaseEntry> Kept,
        IReadOnlyList<(GamebaseEntry Entry, string Reason)> Dropped);

    private sealed record ExcludedGroup(GamebaseGroup Group, int DemoCount, int NonEnglishCount);
}
