using _1g1r_retroplay.Core.Services;

using Microsoft.Extensions.DependencyInjection;

namespace _1g1r_retroplay.Core.DependencyInjection;

public static class CoreServiceCollectionExtensions
{
    /// <summary>
    /// Registers every service owned by the Core project. The UI project calls this once at startup,
    /// so new Core services only need to be added here.
    /// </summary>
    public static IServiceCollection AddCoreServices(this IServiceCollection services)
    {
        services.AddSingleton<IWelcomeService, WelcomeService>();
        services.AddSingleton<IWhdLoadService, WhdLoadService>();

        return services;
    }
}
