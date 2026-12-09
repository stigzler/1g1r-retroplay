namespace _1g1r_retroplay.Core.WHDLoad.Tags;

/// <summary>
/// The tag categories surfaced by the 1G1R UI, in their default priority order.
/// </summary>
public static class TagCategories
{
    public const string Language = "language";
    public const string System = "system";
    public const string Video = "video";
    public const string Edition = "edition";
    public const string Memory = "memory";
    public const string Media = "media";
    public const string Audio = "audio";
    public const string Cpu = "cpu";
    public const string Hardware = "hardware";
    public const string Version = "version";
    public const string Publisher = "publisher";
    public const string Magazine = "magazine";
    public const string Other = "other";

    /// <summary>
    /// Stands for "this archive carries no tag in this category". It is not a tag and never appears in a
    /// filename, but it is a placeable entry in a priority list, so the plain release of a game can be
    /// ranked deliberately instead of always sinking to the bottom behind every tagged variant.
    /// </summary>
    public const string NoTag = "(no tag)";

    public static IReadOnlyList<TagCategory> PriorityCategories { get; } =
    [
        new(
            Language,
            "Language",
            "Language of the in-game text. A filename with no language tag is treated as English.",
            ["En"]),
        new(
            System,
            "System",
            "Chipset or platform the install needs. RetroArch's PUAE core picks the machine from the filename, so AGA/CD32/A1200 boot as an A1200 with 2 MB chip and 8 MB fast RAM while ECS/OCS falls back to a stock A500. A filename with no chipset tag is a plain ECS/OCS install, so it ranks as ECS/OCS.",
            ["AGA", "CD32", "CDTV", "A1200", "A600", "ECS/OCS", "A1000", "Arcadia"]),
        new(
            Video,
            "Video",
            "Region. No NTSC tag means the PAL release, which runs at the speed the music was written for and is what emulators default to; NTSC releases run 17% fast with pitched-up music.",
            ["PAL", "NTSC", "HiRes", "LoRes"]),
        new(
            Edition,
            "Edition",
            "Release quality and variant markers. \"Variant\" covers Crunched, V1, V2 and Version. \"(no tag)\" is the ordinary release, so it sits above every variant and below the improved editions.",
            ["Enhanced", "Uncensored", "NoIntro", NoTag, "AltVersion", "Repacked", "Variant", "Censored", "Shareware", "Preview"]),
        new(
            Memory,
            "Memory",
            "Memory the install expects. A bigger requirement usually means the fuller version, while 512k and LowMem builds are cut down for a stock A500. PUAE's A1200 preset gives 2 MB chip + 8 MB fast, so raise Z3 RAM for the 12 MB and 15 MB builds. \"(no tag)\" is the normal install, which needs nothing special.",
            ["15MB", "12MB", "8MB", "2MB", "1MB", "1MbChip", NoTag, "Fast", "Chip", "Slow", "512k", "LowMem"]),
        new(
            Media,
            "Media",
            "How the archive is packaged. PUAE loads loose files, HDF images and CD-based installs alike; fewer disks means less swapping. \"(no tag)\" is the standard install, so an explicitly reduced or unusual packaging sits below it.",
            ["Files", "Image", "CD", NoTag, "1Disk", "2Disk", "3Disk", "4Disk", "HighDensity", "DOS"]),
        new(
            Audio,
            "Audio",
            "Optional audio devices and content that has been removed. \"(no tag)\" keeps the full Amiga soundtrack, so it sits above every stripped build. If you are not setting up MT-32 MIDI in PUAE, drag \"(no tag)\" above MT32.",
            ["MT32", "AVI", "AudioTracks", NoTag, "NoSpeech", "NoVoice", "NoMusic", "NoMovie"]),
        new(
            Cpu,
            "CPU",
            "68040/68060-specific builds. PUAE emulates both, so the faster build wins; an untagged build runs on any 68000.",
            ["68060", "68040"]),
        new(
            Hardware,
            "Hardware",
            "Kickstart/kernel-specific builds.",
            ["Kernal", "Kernal1.1"]),
        new(
            Version,
            "Version",
            "Prefer release builds over pre-release/beta builds. The version number itself is always the final tie-breaker.",
            ["Release", "PreRelease"],
            IsVersion: true),
    ];

    public static IReadOnlyList<TagCategory> CatalogOnlyCategories { get; } =
    [
        new(Publisher, "Publisher / group", "Publisher, developer or release-group tags.", []),
        new(Magazine, "Magazine / fix / compilation", "Cover-mount, magazine, fix and compilation tags.", []),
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
            : throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown tag category.");
    }
}
