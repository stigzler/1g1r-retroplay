using System.Diagnostics;
using System.Reflection;

using _1g1r_retroplay.Core.Updates;
using _1g1r_retroplay.WPF.Services;

using CommunityToolkit.Mvvm.Input;

namespace _1g1r_retroplay.WPF.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly INavigationService _navigationService;
    private readonly IThemeService _themeService;
    private readonly IUpdateChecker _updateChecker;

    private UpdateInfo? _updateInfo;

    public MainViewModel(INavigationService navigationService, IThemeService themeService, IUpdateChecker updateChecker)
    {
        _navigationService = navigationService;
        _themeService = themeService;
        _updateChecker = updateChecker;

        Title = "1g1r-retroplay";

        _navigationService.CurrentChanged += (_, _) => OnPropertyChanged(nameof(CurrentPage));
        _themeService.ThemeChanged += (_, _) => OnPropertyChanged(nameof(IsDarkTheme));

        _navigationService.NavigateTo<HomeViewModel>();

        // Fire and forget: the badge appears if and when the lookup succeeds.
        _ = CheckForUpdatesAsync();
    }

    public ViewModelBase? CurrentPage => _navigationService.Current;

    public string VersionText => $"Version {GetVersion()}";

    public bool IsUpdateAvailable => _updateInfo?.IsUpdateAvailable == true;

    public string UpdateToolTip => _updateInfo is null
        ? string.Empty
        : $"Version {_updateInfo.LatestVersion.ToString(3)} is available - click to open the download page";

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

    [RelayCommand]
    private void OpenReleasePage()
    {
        string? url = _updateInfo?.ReleasePageUrl;
        if (string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }

    private async Task CheckForUpdatesAsync()
    {
        UpdateInfo? info = await _updateChecker.CheckForUpdatesAsync(GetVersionNumber());
        if (info is null)
        {
            return;
        }

        _updateInfo = info;
        OnPropertyChanged(nameof(IsUpdateAvailable));
        OnPropertyChanged(nameof(UpdateToolTip));
    }

    private static Version GetVersionNumber() =>
        Version.TryParse(GetVersion(), out Version? version) ? version : new Version(1, 0, 0);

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
