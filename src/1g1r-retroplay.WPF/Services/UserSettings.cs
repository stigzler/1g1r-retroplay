namespace _1g1r_retroplay.WPF.Services;

/// <summary>
/// Everything the app remembers between sessions. Stored as JSON under the local application data folder.
/// </summary>
public sealed class UserSettings
{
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
}
