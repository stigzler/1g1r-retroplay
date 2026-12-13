using _1g1r_retroplay.Core.GamebaseCPC.Models;

namespace _1g1r_retroplay.Core.GamebaseCPC.Parsing;

/// <summary>
/// Splits a GameBase CPC file name into the game it belongs to and the part of that game it holds.
/// </summary>
/// <remarks>
/// GameBase writes the parts of a set as <c>&lt;Game&gt; - &lt;part&gt;</c>, sometimes with a qualifier in between
/// (<c>ADI Anglais 3eme (E,F) - Environnement - Disk 1A.dsk</c>, <c>Game Over II (E) - Game Over II - Side 1A.cdt</c>)
/// and sometimes with a note after it (<c>Magnum Pack Vol. 1 (E) - Side A - BMX Kidz.cdt</c>). The game is
/// therefore everything before the first recognised part token, minus a qualifier: the segment immediately in
/// front of the token, provided it carries no parentheses. A parenthesised segment is a title continuation
/// (<c>Teach Yourself Amstrad Basic - A Tutorial Guide - Part 2 (E) - Side A.cdt</c>), never a qualifier.
/// </remarks>
public static class CpcFileNameParser
{
    private const string Separator = " - ";

    // Longest first: "CPM Boot Disk" has to win before "Boot Disk", and "Program Disk" before "Program".
    // A bare "Game" is deliberately absent: "Game Over II" is a title, not a part.
    private static readonly string[] RoleKeywords =
    [
        "CPM Boot Disk",
        "Boot & Game",
        "Boot Disk",
        "Game Disk",
        "Program Disk",
        "Program Disc",
        "Program",
        "Part",
    ];

    private static readonly string[] NumberedKeywords = ["Disk", "Disc", "Side", "Tape", "Face", "SSD"];

    private static readonly Dictionary<string, int> RoleRanks = new(StringComparer.OrdinalIgnoreCase)
    {
        ["CPM Boot Disk"] = 0,
        ["Boot Disk"] = 0,
        ["Boot & Game"] = 0,
        ["Game Disk"] = 1,
        ["Part"] = 2,
        ["Program Disk"] = 3,
        ["Program Disc"] = 3,
        ["Program"] = 3,
    };

    /// <summary>
    /// Takes a path relative to the <c>Games</c> folder apart. Returns <see langword="false"/> only for an empty
    /// name; every other name parses, with <see cref="CpcMediaFamily.None"/> when it names no part.
    /// </summary>
    public static bool TryParse(string? relativePath, out CpcFileNameParts parts)
    {
        parts = null!;

        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return false;
        }

        string normalized = relativePath.Replace('/', '\\').Trim();
        string fileName = Path.GetFileName(normalized);
        if (fileName.Length == 0)
        {
            return false;
        }

        string extension = Path.GetExtension(fileName).ToLowerInvariant();
        string stem = Path.GetFileNameWithoutExtension(fileName);
        string folder = Path.GetDirectoryName(normalized) ?? string.Empty;

        string[] segments = stem.Split(Separator, StringSplitOptions.None);

        int partIndex = -1;
        CpcPartToken token = default;
        for (int index = 1; index < segments.Length; index++)
        {
            if (TryParsePartToken(segments[index], out CpcPartToken candidate))
            {
                partIndex = index;
                token = candidate;
                break;
            }
        }

        if (partIndex < 0)
        {
            parts = new CpcFileNameParts(
                folder,
                fileName,
                extension,
                stem,
                null,
                null,
                null,
                null,
                string.Empty,
                null,
                CpcMediaFamily.None,
                0);
            return true;
        }

        int baseEnd = partIndex;
        string? qualifier = null;
        if (baseEnd >= 2 && IsQualifier(segments[baseEnd - 1]))
        {
            qualifier = segments[baseEnd - 1];
            baseEnd--;
        }

        string baseName = string.Join(Separator, segments, 0, baseEnd);
        string? note = partIndex + 1 < segments.Length
            ? string.Join(Separator, segments, partIndex + 1, segments.Length - partIndex - 1)
            : null;

        parts = new CpcFileNameParts(
            folder,
            fileName,
            extension,
            baseName,
            qualifier,
            token.Keyword,
            token.Number,
            token.Side,
            token.Tail,
            note,
            token.Family,
            token.RoleRank);

        return true;
    }

    private static bool IsQualifier(string segment)
    {
        if (segment.Length == 0)
        {
            return false;
        }

        return !segment.Contains('(', StringComparison.Ordinal)
            && !segment.Contains(')', StringComparison.Ordinal);
    }

    private static bool TryParsePartToken(string segment, out CpcPartToken token)
    {
        token = default;

        string text = segment.Trim();
        if (text.Length == 0)
        {
            return false;
        }

        foreach (string keyword in RoleKeywords)
        {
            if (!TryMatchKeyword(text, keyword, out string rest) || !IsPartSuffix(rest))
            {
                continue;
            }

            SplitSuffix(rest, out int? number, out char? side, out string tail);
            token = new CpcPartToken(keyword, CpcMediaFamily.Role, number, side, tail, RoleRanks[keyword]);
            return true;
        }

        foreach (string keyword in NumberedKeywords)
        {
            if (!TryMatchKeyword(text, keyword, out string rest) || !IsPartSuffix(rest))
            {
                continue;
            }

            SplitSuffix(rest, out int? number, out char? side, out string tail);
            token = new CpcPartToken(keyword, FamilyOf(keyword), number, side, tail, 0);
            return true;
        }

        return false;
    }

    private static bool TryMatchKeyword(string text, string keyword, out string rest)
    {
        rest = string.Empty;

        if (!text.StartsWith(keyword, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (text.Length == keyword.Length)
        {
            return true;
        }

        if (text[keyword.Length] != ' ')
        {
            return false;
        }

        rest = text[(keyword.Length + 1)..].Trim();
        return true;
    }

    /// <summary>
    /// The text after a part keyword has to be a short run of letters and digits: <c>1A</c>, <c>A2</c>, <c>AB</c>,
    /// <c>CD</c>, or nothing at all. Anything else means the keyword was really the start of a word
    /// (<c>Part One (E)</c>, <c>Game Over</c>) and the segment is part of the title.
    /// </summary>
    private static bool IsPartSuffix(string rest)
    {
        if (rest.Length > 3)
        {
            return false;
        }

        foreach (char character in rest)
        {
            if (!char.IsAsciiLetterOrDigit(character))
            {
                return false;
            }
        }

        return true;
    }

    private static void SplitSuffix(string rest, out int? number, out char? side, out string tail)
    {
        number = null;
        side = null;
        tail = string.Empty;

        int index = 0;
        int value = 0;
        while (index < rest.Length && char.IsAsciiDigit(rest[index]))
        {
            value = (value * 10) + (rest[index] - '0');
            index++;
        }

        if (index > 0)
        {
            number = value;
        }

        if (index < rest.Length && char.IsAsciiLetter(rest[index]))
        {
            side = char.ToUpperInvariant(rest[index]);
            index++;
        }

        if (index < rest.Length)
        {
            tail = rest[index..].ToUpperInvariant();
        }
    }

    private static CpcMediaFamily FamilyOf(string keyword) => keyword.ToUpperInvariant() switch
    {
        "SIDE" => CpcMediaFamily.Side,
        "TAPE" => CpcMediaFamily.Tape,
        "FACE" => CpcMediaFamily.Face,
        _ => CpcMediaFamily.Disk,
    };

    private readonly record struct CpcPartToken(
        string Keyword,
        CpcMediaFamily Family,
        int? Number,
        char? Side,
        string Tail,
        int RoleRank);
}
