using DbScriptManager.Api.Registrations;

namespace DbScriptManager.Api.Extensions;

/// <summary>
/// Finds every <see cref="IWebApplicationBuilderRegistration"/> / <see cref="IWebApplicationRegistration"/>
/// in the API assembly and runs it, so adding a feature means adding one class to Registrations/.
/// </summary>
public static class RegisterExtensions
{
    public static void RegisterServices(this WebApplicationBuilder builder, Type scanningType)
    {
        foreach (var registration in GetRegistrations<IWebApplicationBuilderRegistration>(scanningType))
        {
            registration.RegisterServices(builder);
        }
    }

    public static void RegisterPipelineComponents(this WebApplication app, IWebHostEnvironment env, Type scanningType)
    {
        foreach (var registration in GetRegistrations<IWebApplicationRegistration>(scanningType))
        {
            registration.RegisterPipelineComponents(app, env);
        }
    }

    private static IEnumerable<T> GetRegistrations<T>(Type scanningType) where T : IRegistration =>
        scanningType.Assembly.GetTypes()
            .Where(t => t.IsAssignableTo(typeof(T)) && t is { IsAbstract: false, IsInterface: false })
            .OrderBy(t => t.FullName, StringComparer.Ordinal)
            .Select(Activator.CreateInstance)
            .Cast<T>();
}
