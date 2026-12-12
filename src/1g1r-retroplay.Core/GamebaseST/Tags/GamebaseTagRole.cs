namespace _1g1r_retroplay.Core.GamebaseST.Tags;

/// <summary>
/// What a filename tag does to the identity of a game.
/// </summary>
public enum GamebaseTagRole
{
    /// <summary>
    /// Part of what makes this game unique. Two archives whose identity tags differ are different games.
    /// </summary>
    Identity,

    /// <summary>
    /// Release-quality noise such as a crack group or a verified-dump flag. Never affects identity, but
    /// feeds the release-quality priority axis.
    /// </summary>
    Release,

    /// <summary>
    /// Does not affect identity, but lets a better copy win a comparison (language, version, video mode).
    /// </summary>
    Preference,

    /// <summary>
    /// Recorded for the report and the publisher option only. Never affects identity or the ranking.
    /// </summary>
    Catalog,
}
