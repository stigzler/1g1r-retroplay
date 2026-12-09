namespace _1g1r_retroplay.WPF.Services;

public interface IThemeService
{
    ThemeMode Mode { get; }

    /// <summary>True when the theme that is actually rendered is dark.</summary>
    bool IsDarkTheme { get; }

    event EventHandler? ThemeChanged;

    void SetMode(ThemeMode mode);
}
