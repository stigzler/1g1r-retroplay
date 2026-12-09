using System.Text.RegularExpressions;

using _1g1r_retroplay.Core.WHDLoad.Models;
using _1g1r_retroplay.Core.WHDLoad.Tags;

namespace _1g1r_retroplay.Core.WHDLoad.Parsing;

/// <summary>
/// Decomposes a WHDLoad archive filename into its title, version, tags and ids.
/// </summary>
public static partial class WhdLoadFileNameParser
{
    public static bool TryParse(string? fileName, out WHDLoadFileParts? parts)
    {
        parts = null;
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        Match match = FileNamePattern().Match(Path.GetFileName(fileName.Trim()));
        if (!match.Success)
        {
            return false;
        }

        string title = match.Groups["title"].Value;
        string version = match.Groups["version"].Value;
        if (title.Length == 0 || version.Length == 0)
        {
            return false;
        }

        List<string> tags = [];
        List<string> ids = [];
        string rest = match.Groups["rest"].Value;
        foreach (string rawToken in rest.Split('_', StringSplitOptions.RemoveEmptyEntries))
        {
            string token = rawToken.Trim();
            if (token.Length == 0)
            {
                continue;
            }

            if (IdPattern().IsMatch(token))
            {
                ids.AddRange(token.Split('&', StringSplitOptions.RemoveEmptyEntries));
            }
            else
            {
                tags.Add(token);
            }
        }

        parts = new WHDLoadFileParts(title, version, tags, ids);
        return true;
    }

    public static WHDLoadArchive? TryCreateArchive(
        string? fileName,
        long? size = null,
        string? crc = null,
        string? md5 = null,
        string? sha1 = null,
        string? machineName = null)
    {
        if (!TryParse(fileName, out WHDLoadFileParts? parts) || parts is null)
        {
            return null;
        }

        string groupKey = TitleNormalizer.Normalize(parts.Title);
        if (groupKey.Length == 0)
        {
            groupKey = parts.Title.ToLowerInvariant();
        }

        Dictionary<string, List<string>> categoryValues = new(StringComparer.OrdinalIgnoreCase);
        foreach (string tag in parts.Tags)
        {
            TagClassification classification = TagClassifier.Classify(tag);
            foreach (TagAssignment assignment in classification.Assignments)
            {
                if (!categoryValues.TryGetValue(assignment.CategoryKey, out List<string>? values))
                {
                    values = [];
                    categoryValues[assignment.CategoryKey] = values;
                }

                if (!values.Contains(assignment.Value, StringComparer.OrdinalIgnoreCase))
                {
                    values.Add(assignment.Value);
                }
            }
        }

        // WHDLoad-Download-Tool defaults an untagged install to English, so make that explicit.
        if (!categoryValues.ContainsKey(TagCategories.Language))
        {
            categoryValues[TagCategories.Language] = ["En"];
        }

        // Only AGA, CD32, CDTV, Arcadia and the A-models are ever tagged, so no chipset tag means the
        // plain ECS/OCS install. Saying so keeps an Arcadia or A1000 build from outranking it by default.
        if (!categoryValues.ContainsKey(TagCategories.System))
        {
            categoryValues[TagCategories.System] = ["ECS/OCS"];
        }

        // Only NTSC is ever tagged, so its absence means the PAL release the emulator expects.
        if (!categoryValues.TryGetValue(TagCategories.Video, out List<string>? videoValues))
        {
            categoryValues[TagCategories.Video] = ["PAL"];
        }
        else if (!videoValues.Contains("NTSC", StringComparer.OrdinalIgnoreCase))
        {
            videoValues.Add("PAL");
        }

        IReadOnlyDictionary<string, IReadOnlyList<string>> readOnlyCategoryValues = categoryValues.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<string>)pair.Value,
            StringComparer.OrdinalIgnoreCase);

        return new WHDLoadArchive
        {
            FileName = Path.GetFileName(fileName!.Trim()),
            Title = parts.Title,
            GroupKey = groupKey,
            Version = parts.Version,
            ParsedVersion = ParsedVersion.Parse(parts.Version),
            Tags = parts.Tags,
            Ids = parts.Ids,
            CategoryValues = readOnlyCategoryValues,
            Size = size,
            Crc = crc,
            Md5 = md5,
            Sha1 = sha1,
            MachineName = machineName ?? string.Empty,
        };
    }

    [GeneratedRegex(@"^(?<title>.+)_[vV](?<version>[0-9][0-9A-Za-z.\-]*\.[0-9][0-9A-Za-z.\-]*?)(?<rest>(?:_[^_]+)*)\.(?:lha|lzx)$", RegexOptions.CultureInvariant)]
    private static partial Regex FileNamePattern();

    [GeneratedRegex(@"^\d{4}(?:&\d{4})*$", RegexOptions.CultureInvariant)]
    private static partial Regex IdPattern();
}
