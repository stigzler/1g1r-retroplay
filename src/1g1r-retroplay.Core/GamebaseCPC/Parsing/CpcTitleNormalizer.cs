namespace _1g1r_retroplay.Core.GamebaseCPC.Parsing;

/// <summary>
/// Reads the language and platform tags GameBase keeps in a game's <c>Name</c>, and reduces a name to the title
/// used to group re-releases of one game.
/// </summary>
public static class CpcTitleNormalizer
{
    /// <summary>Language codes that appear in a GameBase CPC <c>Name</c>.</summary>
    private static readonly HashSet<string> LanguageCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "E", "F", "G", "S", "I", "D", "NL", "U", "UK", "US", "SW", "DK", "NO", "FI", "PL", "RU", "CZ", "PO",
        "GR", "HB", "JP", "CA", "BR", "KR", "CN", "HU", "RO", "TR", "IL", "AU", "YU", "LV", "LT", "EE",
    };

    private static readonly string[] Articles =
    [
        "The", "Les", "La", "Le", "L'", "Der", "Die", "Das", "Los", "Las", "El", "Il", "Het", "De",
    ];

    /// <summary>
    /// Takes a <c>Name</c> apart: the languages it is released in and whether it is the CPC+ variant.
    /// <c>Hero Quest (E,F) [CPC+]</c> gives languages <c>E</c>, <c>F</c> and the CPC+ flag.
    /// </summary>
    public static (IReadOnlyList<string> Languages, bool IsCpcPlus) ReadTags(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return (Array.Empty<string>(), false);
        }

        List<string> languages = [];
        bool cpcPlus = name.Contains("[CPC+]", StringComparison.OrdinalIgnoreCase);

        foreach (string group in ParenthesisedGroups(name))
        {
            string[] tokens = group.Split([',', '+', '/'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (tokens.Length == 0)
            {
                continue;
            }

            bool allLanguages = true;
            foreach (string token in tokens)
            {
                if (!LanguageCodes.Contains(token))
                {
                    allLanguages = false;
                    break;
                }
            }

            if (!allLanguages)
            {
                continue;
            }

            foreach (string token in tokens)
            {
                string code = token.ToUpperInvariant();
                if (!languages.Contains(code, StringComparer.OrdinalIgnoreCase))
                {
                    languages.Add(code);
                }
            }
        }

        return (languages, cpcPlus);
    }

    /// <summary>
    /// Reduces a <c>Name</c> to the title two releases of the same game share: language and platform tags
    /// removed, a trailing article moved to the front, whitespace collapsed, and case folded so
    /// <c>Amstrad BASIC</c> and <c>Amstrad Basic</c> meet.
    /// </summary>
    public static string NormalizeTitle(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        string title = name.Trim();

        title = RemoveBracketedTags(title);
        title = RemoveLanguageGroups(title);
        title = InvertArticle(title);

        return CollapseWhitespace(title).ToUpperInvariant();
    }

    private static string RemoveBracketedTags(string value)
    {
        // Only the platform tag is bracketed in this collection; a bracket is never part of a title.
        int start;
        while ((start = value.IndexOf('[', StringComparison.Ordinal)) >= 0)
        {
            int end = value.IndexOf(']', start);
            if (end < 0)
            {
                break;
            }

            value = string.Concat(value.AsSpan(0, start), value.AsSpan(end + 1));
        }

        return value;
    }

    private static string RemoveLanguageGroups(string value)
    {
        foreach (string group in ParenthesisedGroups(value))
        {
            string[] tokens = group.Split([',', '+', '/'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (tokens.Length == 0 || tokens.Any(token => !LanguageCodes.Contains(token)))
            {
                continue;
            }

            value = value.Replace("(" + group + ")", " ", StringComparison.Ordinal);
        }

        return value;
    }

    private static string InvertArticle(string value)
    {
        int comma = value.LastIndexOf(',');
        if (comma < 0)
        {
            return value;
        }

        string tail = value[(comma + 1)..].Trim();
        if (!Articles.Contains(tail, StringComparer.OrdinalIgnoreCase))
        {
            return value;
        }

        string head = value[..comma].Trim();
        return head.Length == 0 ? value : tail + " " + head;
    }

    private static string CollapseWhitespace(string value)
    {
        Span<char> buffer = value.Length <= 256 ? stackalloc char[value.Length] : new char[value.Length];
        int length = 0;
        bool pendingSpace = false;

        foreach (char character in value)
        {
            if (char.IsWhiteSpace(character))
            {
                pendingSpace = length > 0;
                continue;
            }

            if (pendingSpace)
            {
                buffer[length++] = ' ';
                pendingSpace = false;
            }

            buffer[length++] = character;
        }

        return new string(buffer[..length]);
    }

    private static IEnumerable<string> ParenthesisedGroups(string value)
    {
        int index = 0;
        while (index < value.Length)
        {
            int start = value.IndexOf('(', index);
            if (start < 0)
            {
                yield break;
            }

            int end = value.IndexOf(')', start);
            if (end < 0)
            {
                yield break;
            }

            yield return value[(start + 1)..end];
            index = end + 1;
        }
    }
}
