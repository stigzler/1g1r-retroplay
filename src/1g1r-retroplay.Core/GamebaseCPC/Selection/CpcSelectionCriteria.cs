namespace _1g1r_retroplay.Core.GamebaseCPC.Selection;

/// <summary>
/// The filters the user mode applies. Only the row is ever at stake here: whichever row wins, the files copied
/// are still the ones that row names in the database, plus the other parts of the same set.
/// </summary>
public sealed record CpcSelectionCriteria
{
    public CpcSelectionMode Mode { get; init; } = CpcSelectionMode.Mdb;

    /// <summary>
    /// Preferred release languages, best first. This only orders the rows of one title; it never drops a row.
    /// Use <see cref="EnglishOnly"/> to filter on language.
    /// </summary>
    public IReadOnlyList<string> LanguagePriority { get; init; } = DefaultLanguagePriority;

    /// <summary>Preferred media, best first, as file extensions without the dot.</summary>
    public IReadOnlyList<string> MediaPriority { get; init; } = DefaultMediaPriority;

    /// <summary>Keep only releases that include English. Rows the database tags in no language are kept.</summary>
    public bool EnglishOnly { get; init; }

    /// <summary>Keep the <c>[CPC+]</c> variants. They need a 6128 Plus and will not run on a plain CPC.</summary>
    public bool IncludeCpcPlus { get; init; } = true;

    /// <summary>Lowest database rating to keep, 1 to 5. One keeps everything.</summary>
    public int MinimumRating { get; init; } = 1;

    public bool ClassicOnly { get; init; }

    public bool FavouritesOnly { get; init; }

    public bool ExcludeAdult { get; init; }

    public bool PlayableOnly { get; init; }

    public bool OriginalOnly { get; init; }

    /// <summary>
    /// Keep one row per title instead of every row. Off by default, because the set ships regional and budget
    /// re-releases as siblings and RomM treats siblings as versions of one game.
    /// </summary>
    public bool OnePerTitle { get; init; }

    public static IReadOnlyList<string> DefaultLanguagePriority { get; } = ["E", "F", "S", "G"];

    public static IReadOnlyList<string> DefaultMediaPriority { get; } = ["dsk", "cdt", "cpr", "rom", "zip"];
}
