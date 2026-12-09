namespace _1g1r_retroplay.Core.Updates;

/// <summary>
/// The outcome of comparing the running build against the newest published GitHub release.
/// </summary>
/// <param name="IsUpdateAvailable">True when the published release is newer than the running build.</param>
/// <param name="CurrentVersion">The version of the running build.</param>
/// <param name="LatestVersion">The version parsed from the newest release tag.</param>
/// <param name="ReleasePageUrl">The web page to send the user to in order to get the release.</param>
/// <param name="ReleaseNotes">The release body, when GitHub supplied one.</param>
public sealed record UpdateInfo(
    bool IsUpdateAvailable,
    Version CurrentVersion,
    Version LatestVersion,
    string ReleasePageUrl,
    string? ReleaseNotes);
