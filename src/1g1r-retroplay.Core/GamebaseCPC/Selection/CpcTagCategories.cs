using _1g1r_retroplay.Core.WHDLoad.Tags;

namespace _1g1r_retroplay.Core.GamebaseCPC.Selection;

/// <summary>
/// The priority axes of a GameBase CPC selection, in their default order.
/// </summary>
/// <remarks>
/// The records are the same <see cref="TagCategory"/> type the Amiga and Atari ST pages use, so the existing
/// priority editor in the UI drives this page too. The database offers far less than a filename DAT does: a
/// row carries its languages, its media extension and a handful of yes/no flags, and nothing else. The flags are
/// checkboxes on the page rather than priority lists, because there is nothing to rank them against.
/// </remarks>
public static class CpcTagCategories
{
    public const string Language = "language";
    public const string Media = "media";

    public static IReadOnlyList<TagCategory> PriorityCategories { get; } =
    [
        new(
            Language,
            "Language",
            "Language of the release, taken from the name in the database, so \"(E,F)\" counts as both. "
            + "This list only orders the rows of a single title, so a value you leave out ranks last rather "
            + "than being dropped; tick \"Only English releases\" under the filters to actually exclude a "
            + "language. Games the database tags in no language at all are kept whichever way you order this.",
            CpcSelectionCriteria.DefaultLanguagePriority),
        new(
            Media,
            "Media",
            "Which file a game runs from. A \".dsk\" floppy image is what Caprice32 and every other CPC core "
            + "mount as a disk. A \".cdt\" is a tape image, which RetroArch's Caprice32 core cannot load at all "
            + "and CrocoDS does not support either, so it is ranked below the disk. \".cpr\" is a cartridge and "
            + "needs a 6128 Plus. The database names one file per game, so this list only settles the few "
            + "titles that are listed twice; it does not turn a disk release into the tape release of the "
            + "same game.",
            CpcSelectionCriteria.DefaultMediaPriority),
    ];

    private static readonly Dictionary<string, TagCategory> CategoriesByKey =
        PriorityCategories.ToDictionary(category => category.Key, StringComparer.OrdinalIgnoreCase);

    public static TagCategory Get(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        return CategoriesByKey.TryGetValue(key, out TagCategory? category)
            ? category
            : throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown GameBase CPC tag category.");
    }
}
