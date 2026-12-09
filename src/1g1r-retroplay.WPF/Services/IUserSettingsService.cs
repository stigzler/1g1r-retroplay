namespace _1g1r_retroplay.WPF.Services;

/// <summary>
/// Loads and stores <see cref="UserSettings"/> so paths and preferences survive a restart.
/// </summary>
public interface IUserSettingsService
{
    UserSettings Current { get; }

    string SettingsPath { get; }

    void Save();
}
