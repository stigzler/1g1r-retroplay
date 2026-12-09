using System.Text;
using System.Text.RegularExpressions;

namespace _1g1r_retroplay.Core.WHDLoad.Models;

/// <summary>
/// Normalises game titles so variants of the same game share a 1G1R group.
/// </summary>
public static partial class TitleNormalizer
{
    public static string Normalize(string title)
    {
        ArgumentNullException.ThrowIfNull(title);

        string stripped = StripEditionSuffix(title);
        StringBuilder builder = new(stripped.Length);
        foreach (char character in stripped)
        {
            if (character == '+')
            {
                // "+" is part of a title ("IK+"), so keep it distinct from the un-suffixed name ("IK").
                builder.Append("plus");
            }
            else if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString();
    }

    public static string StripEditionSuffix(string title)
    {
        ArgumentNullException.ThrowIfNull(title);

        string current = title.Trim();
        while (true)
        {
            Match match = EditionSuffixPattern().Match(current);
            if (!match.Success || match.Index == 0)
            {
                return current;
            }

            current = current[..match.Index].TrimEnd('_', '-', ' ', '.');
        }
    }

    public static bool IsDemoOrPreview(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        return DemoOrPreviewSuffixPattern().IsMatch(title.Trim());
    }

    // Trailing digits are part of the identity ("BasketIslandDemo1" is not "BasketIslandDemo2"),
    // so only the bare word is stripped when grouping.
    [GeneratedRegex(@"(?:Demo|Preview|PreRelease|Enhanced)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex EditionSuffixPattern();

    [GeneratedRegex(@"(?:Demo|Preview|PreRelease)\d*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DemoOrPreviewSuffixPattern();
}
