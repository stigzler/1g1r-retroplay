namespace _1g1r_retroplay.Core.Updates;

public interface IUpdateChecker
{
    /// <summary>
    /// Looks up the newest published release and compares it with <paramref name="currentVersion"/>.
    /// </summary>
    /// <returns>
    /// The comparison, or <c>null</c> when it cannot be made - offline, rate limited, no releases
    /// published yet, or a tag that is not a version number.
    /// </returns>
    Task<UpdateInfo?> CheckForUpdatesAsync(Version currentVersion, CancellationToken cancellationToken = default);
}
