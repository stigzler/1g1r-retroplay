using System.Globalization;
using System.Text;

using _1g1r_retroplay.Core.WHDLoad.Models;
using _1g1r_retroplay.Core.WHDLoad.Tags;

namespace _1g1r_retroplay.Core.WHDLoad.Selection;

/// <summary>
/// Writes a retool-style report showing which archives were kept, which were dropped and why.
/// </summary>
public static class SelectionReportWriter
{
    private const string Separator = "\r\n";

    public static string BuildContent(
        SelectionResult result,
        SelectionCriteria criteria,
        string? sourceDat = null,
        DateTimeOffset? generatedAt = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(criteria);
        ArgumentNullException.ThrowIfNull(criteria.Priorities);

        DateTimeOffset stamp = generatedAt ?? DateTimeOffset.Now;

        List<GroupOutcome> multiRelease = [];
        List<GroupOutcome> singleRelease = [];
        List<WHDLoadArchive> demoExcludes = [];
        List<WHDLoadArchive> nonEnglishExcludes = [];
        List<ExcludedGroup> withoutRelease = [];

        foreach (SelectionGroup group in result.Groups)
        {
            List<WHDLoadArchive> eligible = [];
            int demoCount = 0;
            int nonEnglishCount = 0;
            foreach (WHDLoadArchive archive in group.Archives)
            {
                switch (ArchiveSelector.GetExclusionReason(archive, criteria))
                {
                    case ExclusionReason.DemoOrPreview:
                        demoExcludes.Add(archive);
                        demoCount++;
                        break;
                    case ExclusionReason.NonEnglish:
                        nonEnglishExcludes.Add(archive);
                        nonEnglishCount++;
                        break;
                    default:
                        eligible.Add(archive);
                        break;
                }
            }

            if (eligible.Count == 0)
            {
                withoutRelease.Add(new ExcludedGroup(group, demoCount, nonEnglishCount));
                continue;
            }

            List<WHDLoadArchive> kept;
            if (criteria.OnePerGroup)
            {
                kept = [ArchiveSelector.SelectWinner(eligible, criteria)!];
            }
            else
            {
                kept = eligible
                    .OrderBy(
                        archive => archive,
                        Comparer<WHDLoadArchive>.Create((left, right) => ArchiveSelector.Compare(left, right, criteria)))
                    .ToList();
            }

            List<(WHDLoadArchive Archive, string Reason)> dropped = eligible
                .Where(archive => !kept.Contains(archive))
                .Select(archive => (archive, ArchiveSelector.ExplainPreference(kept[0], archive, criteria)))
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
        AppendPreamble(builder, stamp, sourceDat, criteria, multiRelease, singleRelease, demoExcludes, nonEnglishExcludes, withoutRelease);

        builder.Append("SECTIONS").Append(Separator);
        builder.Append("========").Append(Separator);
        builder.Append("Search for these section names to jump to that part of the file.").Append(Separator).Append(Separator);
        builder.Append("* GAMES WITH MORE THAN ONE RELEASE").Append(Separator);
        builder.Append("* GAMES WITH A SINGLE RELEASE").Append(Separator);
        builder.Append("* EXCLUDED DEMOS AND PREVIEWS").Append(Separator);
        builder.Append("* EXCLUDED NON-ENGLISH RELEASES").Append(Separator);
        builder.Append("* GAMES WITH NO ELIGIBLE RELEASE").Append(Separator).Append(Separator).Append(Separator);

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
                    .Append(" (").Append(DescribeReleaseCount(excluded.Group.Archives.Count))
                    .Append(": ").Append(DescribeCauses(excluded)).Append(')')
                    .Append(Separator);
            }
        }

        return builder.ToString();
    }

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

    public static void Write(
        string path,
        SelectionResult result,
        SelectionCriteria criteria,
        string? sourceDat = null,
        DateTimeOffset? generatedAt = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        File.WriteAllText(
            path,
            BuildContent(result, criteria, sourceDat, generatedAt),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private static void AppendPreamble(
        StringBuilder builder,
        DateTimeOffset stamp,
        string? sourceDat,
        SelectionCriteria criteria,
        IReadOnlyList<GroupOutcome> multiRelease,
        IReadOnlyList<GroupOutcome> singleRelease,
        IReadOnlyList<WHDLoadArchive> demoExcludes,
        IReadOnlyList<WHDLoadArchive> nonEnglishExcludes,
        IReadOnlyList<ExcludedGroup> withoutRelease)
    {
        int kept = multiRelease.Sum(outcome => outcome.Kept.Count) + singleRelease.Sum(outcome => outcome.Kept.Count);
        int lostToPriority = multiRelease.Sum(outcome => outcome.Dropped.Count);
        int archives = kept + lostToPriority + demoExcludes.Count + nonEnglishExcludes.Count;
        int games = multiRelease.Count + singleRelease.Count + withoutRelease.Count;

        builder.Append("1G1R report generated by 1g1r-retroplay on ")
            .Append(stamp.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))
            .Append(Separator);
        builder.Append("Source DAT: ").Append(string.IsNullOrWhiteSpace(sourceDat) ? "(unknown)" : sourceDat).Append(Separator).Append(Separator);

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

        builder.Append(Separator).Append(Separator);

        builder.Append("SETTINGS").Append(Separator);
        builder.Append("========").Append(Separator);
        builder.Append("Keep one archive per game: ").Append(criteria.OnePerGroup).Append(Separator);
        builder.Append("Exclude demos and previews: ").Append(criteria.ExcludeDemos).Append(Separator);
        builder.Append("Exclude non-English releases: ").Append(criteria.ExcludeNonEnglish).Append(Separator);
        builder.Append("Prefer the latest version on a tie: ").Append(criteria.PreferLatestVersion).Append(Separator);
        foreach (KeyValuePair<string, IReadOnlyList<string>> priority in criteria.Priorities)
        {
            builder.Append(DescribeCategory(priority.Key)).Append(": ")
                .Append(priority.Value.Count == 0 ? "(no priorities)" : string.Join(" > ", priority.Value))
                .Append(Separator);
        }

        builder.Append(Separator).Append(Separator);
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
            foreach (WHDLoadArchive archive in outcome.Kept)
            {
                builder.Append("+ ").Append(archive.FileName).Append(Separator);
            }

            foreach ((WHDLoadArchive archive, string reason) in outcome.Dropped)
            {
                builder.Append("  - ").Append(archive.FileName).Append(" [").Append(reason).Append(']').Append(Separator);
            }
        }

        builder.Append(Separator).Append(Separator);
    }

    private static void AppendExcludedSection(
        StringBuilder builder,
        string title,
        string explanation,
        IReadOnlyList<WHDLoadArchive> archives)
    {
        AppendHeading(builder, title, explanation);

        if (archives.Count == 0)
        {
            builder.Append("(none)").Append(Separator);
        }
        else
        {
            foreach (WHDLoadArchive archive in archives.OrderBy(archive => archive.FileName, StringComparer.OrdinalIgnoreCase))
            {
                builder.Append("- ").Append(archive.FileName).Append(Separator);
            }
        }

        builder.Append(Separator).Append(Separator);
    }

    private static void AppendHeading(StringBuilder builder, string title, string explanation)
    {
        builder.Append(title).Append(Separator);
        builder.Append(new string('=', title.Length)).Append(Separator);
        builder.Append(explanation).Append(Separator).Append(Separator);
    }

    private static string DescribeCategory(string categoryKey) =>
        TagCategories.AllCategories
            .FirstOrDefault(category => category.Key.Equals(categoryKey, StringComparison.OrdinalIgnoreCase))
            ?.DisplayName
        ?? categoryKey;

    private static string Format(int value) => value.ToString("N0", CultureInfo.InvariantCulture);

    private sealed record GroupOutcome(
        SelectionGroup Group,
        IReadOnlyList<WHDLoadArchive> Kept,
        IReadOnlyList<(WHDLoadArchive Archive, string Reason)> Dropped);

    private sealed record ExcludedGroup(SelectionGroup Group, int DemoCount, int NonEnglishCount);
}
