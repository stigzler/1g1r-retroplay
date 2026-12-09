using _1g1r_retroplay.WPF.ViewModels;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace _1g1r_retroplay.WPF.Services;

public sealed class NavigationService : INavigationService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<NavigationService> _logger;

    public NavigationService(IServiceProvider services, ILogger<NavigationService> logger)
    {
        _services = services;
        _logger = logger;
    }

    public ViewModelBase? Current { get; private set; }

    public event EventHandler<ViewModelBase?>? CurrentChanged;

    public void NavigateTo(Type viewModelType)
    {
        ArgumentNullException.ThrowIfNull(viewModelType);

        if (!typeof(ViewModelBase).IsAssignableFrom(viewModelType))
        {
            throw new ArgumentException($"{viewModelType} is not a {nameof(ViewModelBase)}.", nameof(viewModelType));
        }

        var viewModel = (ViewModelBase)_services.GetRequiredService(viewModelType);

        Current = viewModel;
        _logger.LogInformation("Navigated to {ViewModel}", viewModelType.Name);
        CurrentChanged?.Invoke(this, viewModel);
    }

    public void NavigateTo<TViewModel>() where TViewModel : ViewModelBase => NavigateTo(typeof(TViewModel));
}
