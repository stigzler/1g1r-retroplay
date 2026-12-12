using System.Text.RegularExpressions;
using _1g1r_retroplay.Core.WHDLoad.Tags;

namespace _1g1r_retroplay.Core.GamebaseST.Tags;

/// <summary>
/// Maps a GamebaseST filename tag to exactly one role and to the priority values it contributes.
/// </summary>
/// <remarks>
/// <para>
/// The profile fails safe: a tag it does not recognise is treated as identity, so an unknown tag can never
/// silently merge two different games. Over-merging destroys data; under-merging only leaves a duplicate to
/// review, and the report lists every group that contains an unrecognised tag.
/// </para>
/// <para>
/// Brackets are never stripped wholesale. Parenthesised text carries publishers, age ranges, versions and
/// edition names that genuinely distinguish products, so only content this profile positively identifies as
/// disposable is discarded.
/// </para>
/// </remarks>
public static class GamebaseTagClassifier
{
    private static readonly Regex CrackPattern = new(
        @"^(?:cr|m)(?:\s+(?<groups>.+))?$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex AlternatePattern = new(
        @"^a\d*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex TrainerPattern = new(
        @"^t(?:\s*\+\d+)?$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex YearPattern = new(
        @"^(?:19|20)\d\d$",
        RegexOptions.Compiled);

    private static readonly Regex VersionPattern = new(
        @"^[vV][.\d][0-9A-Za-z.]*(?:\s+variant\s*\d*)?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex LeadingDotVersionPattern = new(
        @"^[vV]\.(?=\d)",
        RegexOptions.Compiled);

    private static readonly Regex DiskCountPattern = new(
        @"^(?:(?<count>\d+)\s+Disks?|\d+\s+HD|\d+)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex AgeRangePattern = new(
        @"^(?:(?:Under|Over)\s+\d+s?|\d+\s+to\s+\d+s?)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex CompilationSuffixPattern = new(
        @"\b(?:compilation|collection)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex MagazineIssuePattern = new(
        @"^(?:The One #\d+|.*\bIssue\s+\d+)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly HashSet<string> SingleLanguages = new(StringComparer.OrdinalIgnoreCase)
    {
        "En", "Fr", "De", "Sp", "Es", "It", "Nl", "Pl", "Se", "Sv", "Dk", "Da", "Fi", "No", "Cz", "Gr", "Hu", "Po",
    };

    /// <summary>Language combinations that appear as a single tag, e.g. <c>(En-De)</c> and <c>(En- De)</c>.</summary>
    private static readonly Regex LanguageCombinationPattern = new(
        @"^(?:En|Fr|De|Sp|Es|It|Nl)[\s-]+(?:En|Fr|De|Sp|Es|It|Nl)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly HashSet<string> OriginalSpellings = new(StringComparer.OrdinalIgnoreCase)
    {
        "Original",
        "Pasti Original",
        "Pasti Orginal",
        "Pasti Origianl",
        "Past Original",
        "Orignial",
    };

    private static readonly HashSet<string> PreviewSpellings = new(StringComparer.OrdinalIgnoreCase)
    {
        "Demo", "Beta", "Proto", "Preview",
    };

    private static readonly HashSet<string> FreewareSpellings = new(StringComparer.OrdinalIgnoreCase)
    {
        "SW", "PD", "Shareware",
    };

    /// <summary>
    /// Tags that name an add-on or an alternative build of the same title. These are separate products and
    /// must never be merged into the base game.
    /// </summary>
    private static readonly HashSet<string> AddOnSpellings = new(StringComparer.OrdinalIgnoreCase)
    {
        "Datadisk", "Datadisk Version", "Mission Disk 1", "Mission Disk 2", "Mission Disk Volume I",
        "Mission Disk Volume II", "Multiplayer Version", "Giga Version", "Official Presentation",
        "American Civil War", "Vietnam", "Terrain Editor", "Extra Levels",
    };

    private static readonly HashSet<string> BudgetLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        "Kixx", "Kixx XL", "Kixx US Gold", "The Hit Squad", "Medalist", "Smash 16", "Thrift Edition",
        "Box Office", "Action 16", "Again Again", "Enigma Variations", "Euro Gold Starline", "GO! U.S. Gold",
        "Prism Leisure", "Micro Value", "The Electric Ballhaus", "Best Buy",
    };

    private static readonly HashSet<string> MagazineLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        "Atari ST Review", "ST Format", "ST Action", "ST User", "Zero", "The Games Machine", "ACE",
    };

    /// <summary>Compilation labels that do not end in "Compilation" or "Collection".</summary>
    private static readonly HashSet<string> CompilationLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        "Hit Disks Volume 1", "Hit Disks Volume 2", "Hit Disks Volume 3", "Hit Disk v1 Compilation",
        "16 Blitz", "The Gold Collection",
    };

    private static readonly HashSet<string> Publishers = new(StringComparer.OrdinalIgnoreCase)
    {
        "Accrosoft", "Access", "Activision", "AKNeutron", "Alternative Software", "Analog", "Ariolasoft",
        "Argus Press", "Art of Dreams", "Artistech Development", "Atari", "Atari Corporation", "Attic",
        "Audiogenic", "Bethesda Softworks", "Broderbund", "Bug Byte", "Budgie UK", "Cascade", "CDS", "Chip",
        "Cinemaware", "Cobra Soft", "Codemasters", "Cognito Games", "Coktel", "Coktel Vision", "CRL",
        "D & H Games", "Databyte", "Diamond", "Digital Magic", "Domark", "Ecolauto", "Electric Dreams",
        "Electronic Arts", "Elite", "Empire", "Epyx", "Ere Informatique", "ESP Software", "Fanfare",
        "GO! U.S. Gold", "Graftgold", "Grandslam", "Gremlin", "Hewson", "Image Works", "Infocom",
        "Infogrames", "Infomedia", "Jez Price", "Kingsoft", "Legend Software", "Llamasoft", "Logotron",
        "Loriciel", "LucasFilm Games", "Magnetic Scrolls", "Martech", "Mastertronic", "Mathew Brown",
        "Maxis", "Melbourne House", "Microdeal", "Microids", "Millennium", "Mindscape", "Mirrorsoft",
        "Novagen", "Ocean", "Omnitrend Software", "Orthodox", "Oxford Softworks", "Palace", "Paperback Software",
        "Paradox", "PCM Vd Arend", "Penguin Software", "Probe Software", "Psygnosis", "PSS", "Rainbird",
        "Rainbow Arts", "Ready Soft", "R Edwards", "Sales Curve", "Satellite Software", "Silmarils",
        "Simon & Shuster", "Simulmondo", "Sinister Developments", "Softgold", "Softrunner", "Software 2000",
        "Software Agency", "SOS Software", "Spectrum Holobyte", "Starbyte", "Strategic Simulations Inc",
        "Sub Logic", "Synergy Development", "Talent", "Telarium", "Tenstar", "Thalion", "Three-Sixty",
        "Titus", "Tom Hudson", "Tommy Loggren", "Trevin Beattie", "Tynesoft", "UBI Soft", "US Gold",
        "U.S. Gold", "Virgin", "Vulture Publishing", "Windham Classics", "Wired", "Wisisoft", "YM-Rockerz",
    };

    /// <summary>
    /// Tags the profile understands but that carry no identity and no ranking value, such as hardware notes.
    /// </summary>
    private static readonly HashSet<string> DescriptiveSpellings = new(StringComparer.OrdinalIgnoreCase)
    {
        "Loriciel's Gun Required", "TOS 1.0", "docs", "US",
    };

    private static readonly Dictionary<string, string> CrackGroupAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["engima"] = "Enigma",
        ["unkown"] = "Unknown",
        ["unknown"] = "Unknown",
        ["atarilegend"] = "Atari Legend",
        ["atari legend"] = "Atari Legend",
        ["medwayboys"] = "The Medway Boys",
        ["medway boys"] = "The Medway Boys",
        ["supergau"] = "SuperGAU",
        ["ics"] = "ICS",
        ["automation"] = "Automation",
        ["replicants"] = "Replicants",
        ["vapour"] = "Vapour",
        ["superior"] = "Superior",
        ["klapauzius"] = "Klapauzius",
        ["empire"] = "The Empire",
        ["the empire"] = "The Empire",
    };

    /// <summary>
    /// Release flags in descending order of playability, used to pick one value when a name carries several.
    /// </summary>
    private static readonly string[] ReleasePrecedence =
        [GamebaseTagCategories.Cracked, GamebaseTagCategories.Verified, GamebaseTagCategories.Original,
         GamebaseTagCategories.Alternate, GamebaseTagCategories.BadDump];

    /// <summary>
    /// Classifies one bracketed group.
    /// </summary>
    /// <param name="text">The content between the brackets, already trimmed.</param>
    /// <param name="followsYear">
    /// <see langword="true"/> when the previous tag in the filename was a four-digit year. GamebaseST always
    /// writes <c>(title)(year)(publisher)</c>, so an otherwise unknown tag in that position is a publisher.
    /// </param>
    public static GamebaseTagClassification Classify(string text, bool followsYear = false)
    {
        string tag = text?.Trim() ?? string.Empty;

        if (tag.Length == 0)
        {
            return Release(tag, isRecognised: true);
        }

        Match crack = CrackPattern.Match(tag);
        if (crack.Success)
        {
            string groups = crack.Groups["groups"].Value.Trim();
            return new GamebaseTagClassification(
                tag,
                GamebaseTagRole.Release,
                [new TagAssignment(GamebaseTagCategories.Release, GamebaseTagCategories.Cracked),
                 .. ParseCrackGroups(groups).Select(group => new TagAssignment(GamebaseTagCategories.CrackGroup, group))],
                isRecognised: true);
        }

        if (tag == "!")
        {
            return Release(tag, isRecognised: true, GamebaseTagCategories.Verified);
        }

        if (AlternatePattern.IsMatch(tag))
        {
            return Release(tag, isRecognised: true, GamebaseTagCategories.Alternate);
        }

        if (tag.Equals("b", StringComparison.OrdinalIgnoreCase))
        {
            return Release(tag, isRecognised: true, GamebaseTagCategories.BadDump);
        }

        if (tag.Equals("f", StringComparison.OrdinalIgnoreCase))
        {
            return Release(tag, isRecognised: true);
        }

        if (TrainerPattern.IsMatch(tag))
        {
            return Release(tag, isRecognised: true);
        }

        if (YearPattern.IsMatch(tag))
        {
            // A release year is part of the identity, but it is compared by partition rather than as a token,
            // so it contributes no assignment of its own.
            return new GamebaseTagClassification(tag, GamebaseTagRole.Identity, [], isRecognised: true);
        }

        if (tag.Equals("19xx", StringComparison.OrdinalIgnoreCase))
        {
            // A placeholder for an unknown year, so it must not become part of the identity key: an archive
            // marked (19xx) has to merge with its dated siblings.
            return Catalog(tag, GamebaseTagCategories.Other);
        }

        if (VersionPattern.IsMatch(tag))
        {
            return Preference(
                tag,
                isRecognised: true,
                new TagAssignment(GamebaseTagCategories.Version, "Release"),
                new TagAssignment(GamebaseTagCategories.Version, tag));
        }

        if (SingleLanguages.Contains(tag))
        {
            return Preference(tag, isRecognised: true, new TagAssignment(GamebaseTagCategories.Language, NormalizeLanguage(tag)));
        }

        if (LanguageCombinationPattern.IsMatch(tag))
        {
            string[] parts = Regex.Split(tag, @"[\s-]+").Where(part => part.Length > 0).ToArray();
            return Preference(
                tag,
                isRecognised: true,
                [.. parts.Select(part => new TagAssignment(GamebaseTagCategories.Language, NormalizeLanguage(part)))]);
        }

        Match multi = Regex.Match(tag, @"^M(?<n>[2-9])$", RegexOptions.IgnoreCase);
        if (multi.Success)
        {
            return Preference(
                tag,
                isRecognised: true,
                new TagAssignment(GamebaseTagCategories.Language, GamebaseTagCategories.MultiLanguage),
                new TagAssignment(GamebaseTagCategories.Language, "En"));
        }

        if (tag.Equals("Mu", StringComparison.OrdinalIgnoreCase))
        {
            return Preference(
                tag,
                isRecognised: true,
                new TagAssignment(GamebaseTagCategories.Language, GamebaseTagCategories.MultiLanguage),
                new TagAssignment(GamebaseTagCategories.Language, "En"));
        }

        if (DiskCountPattern.IsMatch(tag))
        {
            return new GamebaseTagClassification(tag, GamebaseTagRole.Catalog, [], isRecognised: true);
        }

        if (AgeRangePattern.IsMatch(tag))
        {
            return new GamebaseTagClassification(tag, GamebaseTagRole.Identity, [], isRecognised: true);
        }

        if (PreviewSpellings.Contains(tag))
        {
            // A demo or beta is a different product from the retail release, so it stays in the identity.
            // Only the genuinely unfinished builds also rank below a release build.
            return tag.Equals("Demo", StringComparison.OrdinalIgnoreCase)
                ? new GamebaseTagClassification(tag, GamebaseTagRole.Identity, [], isRecognised: true)
                : new GamebaseTagClassification(
                    tag,
                    GamebaseTagRole.Identity,
                    [new TagAssignment(GamebaseTagCategories.Version, "PreRelease")],
                    isRecognised: true);
        }

        if (FreewareSpellings.Contains(tag))
        {
            return new GamebaseTagClassification(tag, GamebaseTagRole.Identity, [], isRecognised: true);
        }

        if (OriginalSpellings.Contains(tag))
        {
            return Release(tag, isRecognised: true, GamebaseTagCategories.Original);
        }

        if (tag.Equals("Mono", StringComparison.OrdinalIgnoreCase)
            || tag.Equals("Monochrome", StringComparison.OrdinalIgnoreCase))
        {
            return Preference(tag, isRecognised: true, new TagAssignment(GamebaseTagCategories.Video, GamebaseTagCategories.Mono));
        }

        if (tag.Equals("High Res Version", StringComparison.OrdinalIgnoreCase))
        {
            return Preference(tag, isRecognised: true, new TagAssignment(GamebaseTagCategories.Video, GamebaseTagCategories.HighRes));
        }

        if (tag.Equals("Medium Res Version", StringComparison.OrdinalIgnoreCase))
        {
            return Preference(tag, isRecognised: true, new TagAssignment(GamebaseTagCategories.Video, GamebaseTagCategories.MediumRes));
        }

        if (tag.Equals("512k", StringComparison.OrdinalIgnoreCase) || tag.Equals("512K", StringComparison.OrdinalIgnoreCase))
        {
            return Preference(tag, isRecognised: true, new TagAssignment(GamebaseTagCategories.Memory, GamebaseTagCategories.HalfMeg));
        }

        if (tag.Equals("1 Meg", StringComparison.OrdinalIgnoreCase) || tag.Equals("1MB", StringComparison.OrdinalIgnoreCase))
        {
            return Preference(tag, isRecognised: true, new TagAssignment(GamebaseTagCategories.Memory, GamebaseTagCategories.OneMeg));
        }

        if (tag.Equals("HD", StringComparison.OrdinalIgnoreCase))
        {
            return Preference(tag, isRecognised: true, new TagAssignment(GamebaseTagCategories.Tier, Models.GamebaseTier.HardDisk));
        }

        if (tag.Equals("Enhanced", StringComparison.OrdinalIgnoreCase))
        {
            return Preference(tag, isRecognised: true, new TagAssignment(GamebaseTagCategories.Edition, GamebaseTagCategories.EnhancedEdition));
        }

        if (BudgetLabels.Contains(tag))
        {
            return Preference(
                tag,
                isRecognised: true,
                new TagAssignment(GamebaseTagCategories.Edition, GamebaseTagCategories.Budget),
                new TagAssignment(GamebaseTagCategories.Publisher, tag));
        }

        if (AddOnSpellings.Contains(tag))
        {
            return new GamebaseTagClassification(tag, GamebaseTagRole.Identity, [], isRecognised: true);
        }

        if (CompilationLabels.Contains(tag) || CompilationSuffixPattern.IsMatch(tag))
        {
            return Catalog(tag, GamebaseTagCategories.Compilation);
        }

        if (MagazineLabels.Contains(tag) || MagazineIssuePattern.IsMatch(tag))
        {
            return Catalog(tag, GamebaseTagCategories.Magazine);
        }

        if (Publishers.Contains(tag))
        {
            return Catalog(tag, GamebaseTagCategories.Publisher);
        }

        if (DescriptiveSpellings.Contains(tag))
        {
            return Catalog(tag, GamebaseTagCategories.Other);
        }

        if (followsYear)
        {
            // "(title)(year)(publisher)" is the collection's standard shape, so an unknown tag directly after
            // the year is a publisher or developer, not part of the game's identity.
            return Catalog(tag, GamebaseTagCategories.Publisher);
        }

        return new GamebaseTagClassification(tag, GamebaseTagRole.Identity, [], isRecognised: false);
    }

    /// <summary>
    /// Reports whether a tag is a version number, including the <c>v.96 variant 1</c> spelling used for
    /// unreleased builds.
    /// </summary>
    public static bool IsVersionTag(string tag) => VersionPattern.IsMatch(tag.Trim());

    /// <summary>
    /// Restores the leading digit of a version written as <c>v.96</c>, which means 0.96 rather than 96, so it
    /// cannot outrank <c>v2.1</c> when the newest version wins.
    /// </summary>
    public static string NormalizeVersionText(string version)
    {
        ArgumentNullException.ThrowIfNull(version);

        return LeadingDotVersionPattern.Replace(version.Trim(), "v0.");
    }

    /// <summary>
    /// Reduces several release flags on one filename to the single most playable value.
    /// </summary>
    public static string ResolveRelease(IEnumerable<string> releaseValues)
    {
        ArgumentNullException.ThrowIfNull(releaseValues);

        HashSet<string> present = new(releaseValues, StringComparer.OrdinalIgnoreCase);
        foreach (string candidate in ReleasePrecedence)
        {
            if (present.Contains(candidate))
            {
                return candidate;
            }
        }

        return GamebaseTagCategories.Plain;
    }

    private static GamebaseTagClassification Release(string tag, bool isRecognised, string? value = null)
    {
        return new GamebaseTagClassification(
            tag,
            GamebaseTagRole.Release,
            value is null ? [] : [new TagAssignment(GamebaseTagCategories.Release, value)],
            isRecognised);
    }

    private static GamebaseTagClassification Preference(
        string tag,
        bool isRecognised,
        params TagAssignment[] assignments)
    {
        return new GamebaseTagClassification(tag, GamebaseTagRole.Preference, assignments, isRecognised);
    }

    private static GamebaseTagClassification Catalog(string tag, string categoryKey)
    {
        return new GamebaseTagClassification(
            tag,
            GamebaseTagRole.Catalog,
            [new TagAssignment(categoryKey, tag)],
            isRecognised: true);
    }

    private static IEnumerable<string> ParseCrackGroups(string groups)
    {
        if (groups.Length == 0)
        {
            return ["Unknown"];
        }

        return groups
            .Split(['&', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(group => CrackGroupAliases.TryGetValue(group, out string? canonical) ? canonical : group)
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    private static string NormalizeLanguage(string code)
    {
        string lowered = code.ToLowerInvariant();
        return lowered switch
        {
            "en" => "En",
            "fr" => "Fr",
            "de" => "De",
            "sp" or "es" => "Sp",
            "it" => "It",
            "nl" => "Nl",
            _ => char.ToUpperInvariant(lowered[0]) + lowered[1..],
        };
    }
}
