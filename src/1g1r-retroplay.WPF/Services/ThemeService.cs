using System.Windows;

using iNKORE.UI.WPF.Modern;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace _1g1r_retroplay.WPF.Services;

public sealed class ThemeService : IThemeService, IDisposable
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    private readonly ILogger<ThemeService> _logger;
    private ThemeMode _mode;

    public ThemeService(IConfiguration configuration, ILogger<ThemeService> logger)
    {
        _logger = logger;
        _mode = ParseMode(configuration["Theme:Mode"]);

        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        Apply();
    }

    public ThemeMode Mode => _mode;

    public bool IsDarkTheme => _mode switch
    {
        ThemeMode.Dark => true,
        ThemeMode.Light => false,
        _ => IsSystemDark(),
    };

    public event EventHandler? ThemeChanged;

    public void SetMode(ThemeMode mode)
    {
        if (_mode == mode)
        {
            return;
        }

        _mode = mode;
        Apply();
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose() => SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;

    private void Apply()
    {
        var effective = IsDarkTheme ? ApplicationTheme.Dark : ApplicationTheme.Light;
        ThemeManager.Current.ApplicationTheme = effective;
        _logger.LogInformation("Theme mode {Mode}; rendering {Effective}", _mode, effective);
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (_mode != ThemeMode.System ||
            e.Category is not (UserPreferenceCategory.General or UserPreferenceCategory.VisualStyle))
        {
            return;
        }

        // SystemEvents can fire on a background thread; theme changes must run on the UI thread.
        var dispatcher = Application.Current?.Dispatcher;
        dispatcher?.Invoke(() =>
        {
            Apply();
            ThemeChanged?.Invoke(this, EventArgs.Empty);
        });
    }

    private static ThemeMode ParseMode(string? value) =>
        Enum.TryParse<ThemeMode>(value, ignoreCase: true, out var mode) ? mode : ThemeMode.System;

    private static bool IsSystemDark()
    {
        using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
        return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
    }
}
