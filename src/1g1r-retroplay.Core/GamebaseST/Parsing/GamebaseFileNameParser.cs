using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using _1g1r_retroplay.Core.GamebaseST.Models;
using _1g1r_retroplay.Core.GamebaseST.Tags;
using _1g1r_retroplay.Core.WHDLoad.Models;
using _1g1r_retroplay.Core.WHDLoad.Tags;

namespace _1g1r_retroplay.Core.GamebaseST.Parsing;

/// <summary>
/// Turns a GamebaseST <c>.zip</c> name into a title plus classified tags.
/// </summary>
/// <remarks>
/// The parser tokenises rather than strips: every bracketed group becomes a <see cref="Models.GamebaseTag"/>
/// and is then classified. Nothing is discarded for merely being bracketed, because parenthesised text in
/// this collection carries age ranges, publishers, versions and edition names that distinguish products.
/// Punctuation inside the title is also preserved, so "International Karate" and "International Karate +"
/// stay apart.
/// </remarks>
public static partial class GamebaseFileNameParser
{
    /// <summary>
    /// Parses a filename. Returns <see langword="false"/> only when no usable title is left.
    /// </summary>
    public static bool TryParse(string? fileName, out GamebaseFileNameParts? parts)
    {
        parts = null;

        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        string bareName = Path.GetFileName(fileName.Trim());
        string stem = Path.GetFileNameWithoutExtension(bareName);
        if (stem.Length == 0)
        {
            return false;
        }

        List<GamebaseTag> tags = Tokenize(stem, out string rawTitle);

        List<string> releaseValues = [];
        List<string> crackGroups = [];
        List<string> languages = [];
        List<string> editions = [];
        List<string> videos = [];
        List<string> memories = [];
        List<string> versions = [];
        List<string> identityTags = [];
        List<string> unrecognisedTags = [];
        Dictionary<string, List<string>> catalog = new(StringComparer.OrdinalIgnoreCase);

        int? year = null;
        int fileNameDiskCount = 0;
        bool isDemoOrPreview = false;
        string? tagVersion = null;
        string? previousTag = null;

        foreach (GamebaseTag tag in tags)
        {
            // "(19xx)" occupies the year slot even though it holds no year, so the tag after it is still a
            // publisher rather than part of the identity.
            bool followsYear = previousTag is not null
                && (YearPattern().IsMatch(previousTag)
                    || previousTag.Equals("19xx", StringComparison.OrdinalIgnoreCase));
            GamebaseTagClassification classification = GamebaseTagClassifier.Classify(tag.Text, followsYear);
            previousTag = tag.Text;

            switch (classification.Role)
            {
                case GamebaseTagRole.Identity:
                    identityTags.Add(tag.Text);

                    if (year is null && YearPattern().IsMatch(tag.Text))
                    {
                        year = int.Parse(tag.Text, System.Globalization.CultureInfo.InvariantCulture);
                    }

                    if (tag.Text.Equals("Demo", StringComparison.OrdinalIgnoreCase)
                        || tag.Text.Equals("Beta", StringComparison.OrdinalIgnoreCase)
                        || tag.Text.Equals("Proto", StringComparison.OrdinalIgnoreCase)
                        || tag.Text.Equals("Preview", StringComparison.OrdinalIgnoreCase))
                    {
                        isDemoOrPreview = true;
                    }

                    break;

                case GamebaseTagRole.Release:
                    foreach (TagAssignment assignment in classification.Assignments)
                    {
                        if (assignment.CategoryKey == GamebaseTagCategories.Release)
                        {
                            releaseValues.Add(assignment.Value);
                        }
                        else if (assignment.CategoryKey == GamebaseTagCategories.CrackGroup)
                        {
                            crackGroups.Add(assignment.Value);
                        }
                    }

                    break;

                case GamebaseTagRole.Preference:
                    foreach (TagAssignment assignment in classification.Assignments)
                    {
                        switch (assignment.CategoryKey)
                        {
                            case GamebaseTagCategories.Language:
                                languages.Add(assignment.Value);
                                break;
                            case GamebaseTagCategories.Edition:
                                editions.Add(assignment.Value);
                                break;
                            case GamebaseTagCategories.Video:
                                videos.Add(assignment.Value);
                                break;
                            case GamebaseTagCategories.Memory:
                                memories.Add(assignment.Value);
                                break;
                            case GamebaseTagCategories.Version:
                                versions.Add(assignment.Value);
                                break;
                            case GamebaseTagCategories.Tier:
                            case GamebaseTagCategories.CrackGroup:
                            case GamebaseTagCategories.Release:
                                break;
                            default:
                                break;
                        }
                    }

                    break;

                case GamebaseTagRole.Catalog:
                    if (classification.Assignments.Count > 0)
                    {
                        foreach (TagAssignment assignment in classification.Assignments)
                        {
                            if (!catalog.TryGetValue(assignment.CategoryKey, out List<string>? list))
                            {
                                list = [];
                                catalog[assignment.CategoryKey] = list;
                            }

                            list.Add(assignment.Value);
                        }
                    }

                    break;

                default:
                    break;
            }

            if (!classification.IsRecognised)
            {
                unrecognisedTags.Add(tag.Text);
            }

            Match diskMatch = DiskCountPattern().Match(tag.Text);
            if (diskMatch.Success && diskMatch.Groups["count"].Success)
            {
                fileNameDiskCount = Math.Max(
                    fileNameDiskCount,
                    int.Parse(diskMatch.Groups["count"].Value, System.Globalization.CultureInfo.InvariantCulture));
            }

            if (tagVersion is null && GamebaseTagClassifier.IsVersionTag(tag.Text))
            {
                tagVersion = tag.Text;
            }
        }

        string title = CleanTitle(rawTitle, out string? titleVersion);
        if (title.Length == 0)
        {
            return false;
        }

        string version = GamebaseTagClassifier.NormalizeVersionText(tagVersion ?? titleVersion ?? string.Empty);
        if (TitleNormalizer.IsDemoOrPreview(title))
        {
            isDemoOrPreview = true;
        }

        Dictionary<string, IReadOnlyList<string>> categoryValues = new(StringComparer.OrdinalIgnoreCase)
        {
            [GamebaseTagCategories.Release] = [GamebaseTagClassifier.ResolveRelease(releaseValues)],
            [GamebaseTagCategories.Language] = languages.Count > 0 ? Distinct(languages) : ["En"],
            [GamebaseTagCategories.Edition] = editions.Count > 0 ? Distinct(editions) : [GamebaseTagCategories.Retail],
            [GamebaseTagCategories.Video] = videos.Count > 0 ? Distinct(videos) : [GamebaseTagCategories.Color],
            [GamebaseTagCategories.Memory] = memories.Count > 0 ? Distinct(memories) : [GamebaseTagCategories.StandardMemory],
            [GamebaseTagCategories.Version] = versions.Count > 0 ? Distinct(versions) : ["Release"],
            [GamebaseTagCategories.CrackGroup] = Distinct(crackGroups),
        };

        foreach ((string key, List<string> values) in catalog)
        {
            categoryValues[key] = Distinct(values);
        }

        StringBuilder keyBuilder = new();
        keyBuilder.Append(NormalizeTitleForGrouping(title));
        foreach (string identityTag in identityTags)
        {
            if (YearPattern().IsMatch(identityTag))
            {
                continue;
            }

            keyBuilder.Append('|').Append(TitleNormalizer.Normalize(identityTag));
        }

        parts = new GamebaseFileNameParts
        {
            FileName = bareName,
            Title = title,
            BaseGroupKey = keyBuilder.ToString(),
            Year = year,
            Version = version,
            ParsedVersion = ParsedVersion.Parse(version),
            Tags = tags,
            IdentityTags = identityTags,
            UnrecognisedTags = unrecognisedTags,
            CategoryValues = categoryValues,
            FileNameDiskCount = fileNameDiskCount,
            IsDemoOrPreview = isDemoOrPreview,
        };

        return true;
    }

    /// <summary>
    /// Splits a stem into its bracketed groups and the text between them.
    /// </summary>
    /// <remarks>
    /// The closing bracket is whichever of <c>)</c> or <c>]</c> comes first, because real names contain
    /// <c>(2 Disks][!]</c>. An unclosed bracket is treated as title text rather than swallowed.
    /// </remarks>
    public static List<GamebaseTag> Tokenize(string stem, out string title)
    {
        ArgumentNullException.ThrowIfNull(stem);

        List<GamebaseTag> tags = [];
        StringBuilder titleBuilder = new();
        int index = 0;

        while (index < stem.Length)
        {
            char current = stem[index];
            if (current is '(' or '[')
            {
                int close = FindClose(stem, index);
                if (close < 0)
                {
                    titleBuilder.Append(stem[index..]);
                    break;
                }

                tags.Add(new GamebaseTag(stem[(index + 1)..close].Trim(), current == '['));
                index = close + 1;
                continue;
            }

            titleBuilder.Append(current);
            index++;
        }

        title = titleBuilder.ToString();
        return tags;
    }

    private static int FindClose(string stem, int openIndex)
    {
        for (int index = openIndex + 1; index < stem.Length; index++)
        {
            if (stem[index] is ')' or ']')
            {
                return index;
            }
        }

        return -1;
    }

    private static string CleanTitle(string rawTitle, out string? version)
    {
        version = null;

        string title = rawTitle.Replace('_', ' ');
        title = WhitespacePattern().Replace(title, " ").Trim();

        Match match = TrailingVersionPattern().Match(title);
        if (match.Success)
        {
            version = match.Groups["v"].Value;
            title = title[..match.Index];
        }

        return title.TrimEnd('-', ' ', '.');
    }

    private static IReadOnlyList<string> Distinct(List<string> values) =>
        values.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>
    /// Normalises a title for grouping, ignoring a trailing article so that
    /// <c>3D Construction Kit, The</c> and <c>3D Construction Kit</c> are one game.
    /// </summary>
    private static string NormalizeTitleForGrouping(string title)
    {
        Match article = TrailingArticlePattern().Match(title);
        string bare = article.Success ? title[..article.Index] : title;

        return TitleNormalizer.Normalize(bare.TrimEnd(',', ' '));
    }

    [GeneratedRegex(@"^(?:19|20)\d\d$", RegexOptions.CultureInvariant)]
    private static partial Regex YearPattern();

    [GeneratedRegex(@"^(?:(?<count>\d+)\s+Disks?|\d+\s+HD|\d+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DiskCountPattern();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespacePattern();

    [GeneratedRegex(@",\s*(?:The|A|An)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TrailingArticlePattern();

    [GeneratedRegex(
        @"\s+(?<v>[vV]\d[0-9A-Za-z.]*|[vV]\.[0-9A-Za-z.]*|\d+(?:\.\d+)+[A-Za-z]*)$",
        RegexOptions.CultureInvariant)]
    private static partial Regex TrailingVersionPattern();
}
