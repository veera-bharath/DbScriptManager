using System.Reflection;
using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Configuration;
using DbScriptManager.Domain.Constants;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DbScriptManager.Application;

public static class DependencyInjection
{
    private const string ServiceSuffix = "Services";

    /// <summary>
    /// Registers every class whose name ends with "Services" against its matching I…Services interface.
    /// Lifetime is Scoped unless the class has <see cref="DependencyInjectionType"/>.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AuthTokenConfig>()
            .Bind(configuration.GetSection(AuthTokenConfig.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.Configure<BootstrapAdminConfig>(configuration.GetSection(BootstrapAdminConfig.SectionName));
        services.AddSingleton(TimeProvider.System);

        foreach (var serviceType in FindServiceTypes())
        {
            var contract = serviceType.GetInterface($"I{serviceType.Name}") ?? serviceType;
            services.Add(new ServiceDescriptor(contract, serviceType, LifetimeOf(serviceType)));
        }

        return services;
    }

    private static IEnumerable<Type> FindServiceTypes() =>
        Assembly.GetExecutingAssembly().GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsPublic: true } && t.Name.EndsWith(ServiceSuffix));

    private static ServiceLifetime LifetimeOf(Type serviceType) =>
        serviceType.GetCustomAttribute<DependencyInjectionType>()?.Lifetime switch
        {
            GeneralConstants.DependencyInjectionTypes.Singleton => ServiceLifetime.Singleton,
            GeneralConstants.DependencyInjectionTypes.Transient => ServiceLifetime.Transient,
            _ => ServiceLifetime.Scoped
        };
}
