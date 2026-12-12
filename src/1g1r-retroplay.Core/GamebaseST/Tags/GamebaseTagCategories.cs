using _1g1r_retroplay.Core.GamebaseST.Models;
using _1g1r_retroplay.Core.WHDLoad.Tags;

namespace _1g1r_retroplay.Core.GamebaseST.Tags;

/// <summary>
/// The priority axes of a GamebaseST selection, in their default order.
/// </summary>
/// <remarks>
/// The records are the same <see cref="TagCategory"/> type the WHDLoad page uses, so the existing priority
/// editor in the UI drives this page too; only the keys and default orders differ.
/// </remarks>
public static class GamebaseTagCategories
{
    public const string Tier = "tier";
    public const string Release = "release";
    public const string Language = "language";
    public const string CrackGroup = "crackgroup";
    public const string Edition = "edition";
    public const string Video = "video";
    public const string Memory = "memory";
    public const string Version = "version";

    public const string Publisher = "publisher";
    public const string Compilation = "compilation";
    public const string Magazine = "magazine";
    public const string Other = "other";

    /// <summary>
    /// The placeholder a priority list uses for "this archive carries no value for the category". Shared with
    /// the WHDLoad page so the same priority editor drives both.
    /// </summary>
    public const string NoTag = TagCategories.NoTag;

    // Release-quality values. "Plain" is an archive with no release flag at all.
    public const string Cracked = "Cracked";
    public const string Plain = "Plain";
    public const string Verified = "Verified";
    public const string Original = "Original";
    public const string Alternate = "Alt";
    public const string BadDump = "Bad";

    // Edition values.
    public const string Retail = "Retail";
    public const string Budget = "Budget";
    public const string EnhancedEdition = "Enhanced";

    // Video values.
    public const string Color = "Color";
    public const string Mono = "Mono";
    public const string HighRes = "HighRes";
    public const string MediumRes = "MediumRes";

    // Memory values.
    public const string OneMeg = "1 Meg";
    public const string HalfMeg = "512k";
    public const string StandardMemory = "Standard";

    public const string MultiLanguage = "Multi";

    public static IReadOnlyList<TagCategory> PriorityCategories { get; } =
    [
        new(
            Tier,
            "Tier",
            "Which folder the archive came from. \"ST\" is a single-file floppy image and drops straight into "
            + "RetroArch. \"STX\" is the same shape and keeps the original copy protection, which the Hatari core "
            + "emulates, so it also just runs. \"HD\" is a hard-disk install: it ships as a boot floppy plus a "
            + "nested hard-disk archive. RetroArch cannot hand the core a host folder, so it needs manual setup, "
            + "but standalone Hatari (--harddisk) and Steem SSE run it as-is. It is ranked last, not dropped.",
            [GamebaseTier.Standard, GamebaseTier.Stx, GamebaseTier.HardDisk]),
        new(
            Release,
            "Release quality",
            "How playable the copy is. \"Cracked\" has the copy protection removed and is what a pick-up-and-play "
            + "set wants. \"Plain\" carries no flag and is usually already patched. \"Verified\" and \"Original\" "
            + "are clean dumps of the protected original. \"Bad\" is a known bad dump.",
            [Cracked, Plain, Verified, Original, Alternate, BadDump]),
        new(
            Language,
            "Language",
            "Language of the in-game text. A filename with no language tag is treated as English. "
            + "\"Multi\" covers the (M3)/(M5)/(Mu) multi-language releases, which include English.",
            ["En", MultiLanguage, "De", "Fr", "Sp", "It"]),
        new(
            CrackGroup,
            "Crack group",
            "Which group produced the crack. No community ranking of Atari ST crack groups exists, so this "
            + "starting order is assembled from scene interviews and each group's reputation for reliably "
            + "removing protection - it is not an authoritative list. Reorder or empty it as you see fit. "
            + "Groups you do not list rank last, and a crack group is only ever compared against another crack.",
            ["Replicants", "Automation", "Vapour", "The Medway Boys", "Pompey Pirates", "Superior",
             "Elite", "The Empire", "Delight", "Klapauzius"]),
        new(
            Edition,
            "Edition",
            "Retail or budget re-release. \"(no tag)\" never appears here because an untagged archive is Retail. "
            + "Budget labels (Kixx, Hit Squad, ...) are usually identical to the retail release but are "
            + "occasionally cut down.",
            [EnhancedEdition, Retail, Budget]),
        new(
            Video,
            "Video mode",
            "Mono and monochrome builds only draw on a monochrome monitor, and the high/medium resolution "
            + "versions are separate builds. Colour is the normal release.",
            [Color, Mono, HighRes, MediumRes]),
        new(
            Memory,
            "Memory",
            "Some games ship a 512k cut-down build alongside the 1 MB release. The bigger build is the fuller "
            + "one.",
            [OneMeg, StandardMemory, HalfMeg]),
        new(
            Version,
            "Version",
            "Prefer release builds over beta builds. The version number itself is always the final tie-breaker.",
            ["Release", "PreRelease"],
            IsVersion: true),
    ];

    public static IReadOnlyList<TagCategory> CatalogOnlyCategories { get; } =
    [
        new(Publisher, "Publisher / label", "Publisher, developer and budget re-release labels.", []),
        new(Compilation, "Compilation", "The compilation a disk was lifted from.", []),
        new(Magazine, "Magazine / cover disk", "Magazine and cover-disk tags.", []),
        new(Other, "Other / unclassified", "Tags that do not match any known category.", []),
    ];

    public static IReadOnlyList<TagCategory> AllCategories { get; } =
        PriorityCategories.Concat(CatalogOnlyCategories).ToList();

    private static readonly Dictionary<string, TagCategory> CategoriesByKey =
        AllCategories.ToDictionary(category => category.Key, StringComparer.OrdinalIgnoreCase);

    public static TagCategory Get(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        return CategoriesByKey.TryGetValue(key, out TagCategory? category)
            ? category
            : throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown GamebaseST tag category.");
    }
}
