using _1g1r_retroplay.Core.GamebaseCPC.Output;
using _1g1r_retroplay.Core.GamebaseCPC.Selection;
using _1g1r_retroplay.Core.GamebaseST.Output;

namespace _1g1r_retroplay.WPF.Services;

/// <summary>
/// Everything the app remembers between sessions. Stored as JSON under the local application data folder.
/// </summary>
/// <remarks>
/// The pages keep separate settings so switching standard does not carry one set's paths or priorities
/// into another.
/// </remarks>
public sealed class UserSettings
{
    // --- Amiga (Turran FTP Retroplay / WHDLoad) -------------------------------------------------

    public string? DatPath { get; set; }

    /// <summary>
    /// The folder the last list was written to. Used as the starting folder for the next save.
    /// </summary>
    public string? LastListDirectory { get; set; }

    public bool OnePerGroup { get; set; } = true;

    public bool ExcludeDemos { get; set; } = true;

    public bool ExcludeNonEnglish { get; set; } = true;

    public bool PreferLatestVersion { get; set; } = true;

    public bool WriteReport { get; set; } = true;

    /// <summary>
    /// Ordered priority values per category key. A key that is absent keeps the built-in default order;
    /// a key with an empty list means the user removed every value for that axis.
    /// </summary>
    public Dictionary<string, List<string>> Priorities { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    // --- Atari ST (GamebaseST) -----------------------------------------------------------------

    /// <summary>The <c>Games</c> folder of a GamebaseST collection.</summary>
    public string? GamesRoot { get; set; }

    /// <summary>The folder the last set was written to.</summary>
    public string? LastOutputDirectory { get; set; }

    public bool GamebaseOnePerGroup { get; set; } = true;

    public bool GamebaseExcludeDemos { get; set; } = true;

    public bool GamebaseExcludeNonEnglish { get; set; } = true;

    public bool GamebasePreferLatestVersion { get; set; } = true;

    public bool GamebasePreferFewerDisks { get; set; } = true;

    public bool GamebaseTreatPublisherAsIdentity { get; set; }

    public GamebaseMultiDiskMode GamebaseMultiDiskMode { get; set; } = GamebaseMultiDiskMode.EmbedPlaylist;

    /// <summary>
    /// The output extras all default to off: the output folder is meant to be handed straight to a library
    /// manager, and anything that is not a game archive gets imported as one.
    /// </summary>
    public bool GamebasePreserveTierFolders { get; set; }

    public bool GamebaseWriteReport { get; set; }

    public bool GamebaseWriteManifest { get; set; }

    public GamebaseOutputMode GamebaseOutputMode { get; set; } = GamebaseOutputMode.Copy;

    /// <summary>Ordered priority values per GamebaseST category key.</summary>
    public Dictionary<string, List<string>> GamebasePriorities { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    // --- Amstrad CPC (GameBase CPC) -----------------------------------------------------------

    /// <summary>The folder holding <c>Amstrad CPC.mdb</c> and its <c>Games</c> folder.</summary>
    public string? CpcCollectionRoot { get; set; }

    public string? CpcOutputFolder { get; set; }

    /// <summary>
    /// Which authority decides the set. The default follows the database, because that is the set the GameBase
    /// authors curated and this page has no ranking of its own to improve on it.
    /// </summary>
    public CpcSelectionMode CpcSelectionMode { get; set; } = CpcSelectionMode.Mdb;

    public CpcOutputLayout CpcOutputLayout { get; set; } = CpcOutputLayout.RomM;

    public CpcCopyMode CpcCopyMode { get; set; } = CpcCopyMode.Copy;

    public bool CpcIncludeCpcPlus { get; set; } = true;

    public int CpcMinimumRating { get; set; } = 1;

    public bool CpcClassicOnly { get; set; }

    public bool CpcFavouritesOnly { get; set; }

    public bool CpcExcludeAdult { get; set; }

    public bool CpcEnglishOnly { get; set; }

    public bool CpcPlayableOnly { get; set; }

    public bool CpcOriginalOnly { get; set; }

    public bool CpcOnePerTitle { get; set; }

    /// <summary>
    /// On by default: a multi-disk CPC game is unplayable without one, and RomM and RetroArch both read it.
    /// </summary>
    public bool CpcWritePlaylist { get; set; } = true;

    /// <summary>
    /// Off by default, like the Atari ST page: the output folder is meant to be handed straight to a library
    /// manager, and anything that is not a game file gets imported as one.
    /// </summary>
    public bool CpcWriteReport { get; set; }

    public bool CpcWriteManifest { get; set; }

    /// <summary>Ordered priority values per GameBase CPC category key.</summary>
    public Dictionary<string, List<string>> CpcPriorities { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
