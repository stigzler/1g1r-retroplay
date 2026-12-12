using _1g1r_retroplay.Core.GamebaseST.Output;

namespace _1g1r_retroplay.WPF.Services;

/// <summary>
/// Everything the app remembers between sessions. Stored as JSON under the local application data folder.
/// </summary>
/// <remarks>
/// The two pages keep separate settings so switching standard does not carry one set's paths or priorities
/// into the other.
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
}
