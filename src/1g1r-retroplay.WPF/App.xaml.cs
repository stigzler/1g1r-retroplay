using System.IO;
using System.Windows;
using System.Windows.Threading;

using _1g1r_retroplay.Core.DependencyInjection;
using _1g1r_retroplay.WPF.Services;
using _1g1r_retroplay.WPF.ViewModels;
using _1g1r_retroplay.WPF.Views.Windows;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace _1g1r_retroplay.WPF;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _serviceProvider = BuildServiceProvider();

        // Touch the theme service so the saved theme is applied before the first window renders.
        _serviceProvider.GetRequiredService<IThemeService>();

        DispatcherUnhandledException += OnDispatcherUnhandledException;

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }

    private static ServiceProvider BuildServiceProvider()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
            .Build();

        var services = new ServiceCollection();

        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging(builder => builder
            .AddConfiguration(configuration.GetSection("Logging"))
            .AddDebug());

        // Services owned by the Core project.
        services.AddCoreServices();

        // UI services.
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IFileDialogService, FileDialogService>();
        services.AddSingleton<IUserSettingsService, UserSettingsService>();

        // ViewModels: the shell lives for the whole session, pages are recreated per navigation.
        services.AddSingleton<MainViewModel>();
        services.AddTransient<AmigaViewModel>();
        services.AddTransient<AtariStViewModel>();
        services.AddTransient<CpcViewModel>();
        services.AddTransient<HelpViewModel>();

        // Windows.
        services.AddSingleton<MainWindow>();

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _serviceProvider?.GetService<ILogger<App>>()?.LogError(e.Exception, "Unhandled exception");
        WriteCrashLog(e.Exception);

        MessageBox.Show(
            e.Exception.Message,
            "Unexpected error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);

        e.Handled = true;
    }

    /// <summary>
    /// The message box shows only the message, and the debug logger is invisible outside a debugger, so keep
    /// the full exception somewhere the user can find it.
    /// </summary>
    private static void WriteCrashLog(Exception exception)
    {
        try
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "1g1r-retroplay");
            Directory.CreateDirectory(folder);

            File.AppendAllText(
                Path.Combine(folder, "error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (Exception logException) when (logException is IOException or UnauthorizedAccessException)
        {
            // Losing the log must never replace the error the user is already looking at.
        }
    }
}

