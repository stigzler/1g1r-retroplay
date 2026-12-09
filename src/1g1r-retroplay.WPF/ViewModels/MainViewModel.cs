using System.Reflection;

using _1g1r_retroplay.WPF.Services;

using CommunityToolkit.Mvvm.Input;

namespace _1g1r_retroplay.WPF.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly INavigationService _navigationService;
    private readonly IThemeService _themeService;

    public MainViewModel(INavigationService navigationService, IThemeService themeService)
    {
        _navigationService = navigationService;
        _themeService = themeService;

        Title = "1g1r-retroplay";

        _navigationService.CurrentChanged += (_, _) => OnPropertyChanged(nameof(CurrentPage));
        _themeService.ThemeChanged += (_, _) => OnPropertyChanged(nameof(IsDarkTheme));

        _navigationService.NavigateTo<HomeViewModel>();
    }

    public ViewModelBase? CurrentPage => _navigationService.Current;

    public string VersionText => $"Version {GetVersion()}";

    public bool IsDarkTheme
    {
        get => _themeService.IsDarkTheme;
        set
        {
            if (value == _themeService.IsDarkTheme)
            {
                return;
            }

            _themeService.SetMode(value ? ThemeMode.Dark : ThemeMode.Light);
        }
    }

    [RelayCommand]
    private void Navigate(Type? viewModelType)
    {
        if (viewModelType is not null)
        {
            _navigationService.NavigateTo(viewModelType);
        }
    }

    private static string GetVersion()
    {
        Assembly assembly = typeof(MainViewModel).Assembly;

        // The informational version is the nice "1.0.0" form; the SDK may append "+<commit>" to it.
        string? informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            int metadata = informational.IndexOf('+', StringComparison.Ordinal);
            return metadata > 0 ? informational[..metadata] : informational;
        }

        return assembly.GetName().Version?.ToString(3) ?? "1.0.0";
    }
}
