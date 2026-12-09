using System.Globalization;
using System.Text.RegularExpressions;

namespace _1g1r_retroplay.Core.WHDLoad.Models;

/// <summary>
/// A version string from a filename, split into numeric components plus an optional suffix such as "a" or "-B".
/// </summary>
public sealed partial class ParsedVersion : IComparable<ParsedVersion>
{
    private ParsedVersion(string raw, IReadOnlyList<int> numbers, string suffix, bool isPreRelease)
    {
        Raw = raw;
        Numbers = numbers;
        Suffix = suffix;
        IsPreRelease = isPreRelease;
    }

    public string Raw { get; }

    public IReadOnlyList<int> Numbers { get; }

    public string Suffix { get; }

    public bool IsPreRelease { get; }

    public static ParsedVersion Parse(string? version)
    {
        string raw = version?.Trim() ?? string.Empty;
        if (raw.Length == 0)
        {
            return new ParsedVersion(string.Empty, [], string.Empty, false);
        }

        List<int> numbers = [];
        List<string> suffixParts = [];
        foreach (Match match in VersionPartPattern().Matches(raw))
        {
            if (match.Groups["digits"].Success)
            {
                if (int.TryParse(match.Groups["digits"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int number))
                {
                    numbers.Add(number);
                }
            }
            else if (match.Groups["text"].Success)
            {
                suffixParts.Add(match.Groups["text"].Value);
            }
        }

        string suffix = string.Concat(suffixParts);
        bool isPreRelease = suffix.Contains("pre", StringComparison.OrdinalIgnoreCase)
            || suffix.Contains("beta", StringComparison.OrdinalIgnoreCase)
            || suffix.Contains("alpha", StringComparison.OrdinalIgnoreCase)
            || suffix.Contains("rc", StringComparison.OrdinalIgnoreCase);

        return new ParsedVersion(raw, numbers, suffix, isPreRelease);
    }

    public int CompareTo(ParsedVersion? other)
    {
        if (other is null)
        {
            return 1;
        }

        int count = Math.Max(Numbers.Count, other.Numbers.Count);
        for (int index = 0; index < count; index++)
        {
            int left = index < Numbers.Count ? Numbers[index] : 0;
            int right = index < other.Numbers.Count ? other.Numbers[index] : 0;
            if (left != right)
            {
                return left.CompareTo(right);
            }
        }

        if (IsPreRelease != other.IsPreRelease)
        {
            return IsPreRelease ? -1 : 1;
        }

        return string.Compare(Suffix, other.Suffix, StringComparison.OrdinalIgnoreCase);
    }

    public override string ToString() => Raw;

    [GeneratedRegex(@"(?<digits>\d+)|(?<text>[A-Za-z]+)", RegexOptions.CultureInvariant)]
    private static partial Regex VersionPartPattern();
}
