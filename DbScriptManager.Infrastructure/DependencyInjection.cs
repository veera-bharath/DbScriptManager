using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Domain.Constants;
using DbScriptManager.Infrastructure.Identity;
using DbScriptManager.Infrastructure.Persistence;
using DbScriptManager.Infrastructure.Persistence.Configuration;
using DbScriptManager.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DbScriptManager.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<AuditSaveChangesInterceptor>();

        services.AddDbContext<ApplicationDBContext>((serviceProvider, options) => options
            .UseSqlServer(ReadConnectionString(serviceProvider.GetRequiredService<IConfiguration>()))
            // Users are deactivated, never soft-deleted, so the soft-delete filter on User can't hide
            // the owner of an API key or refresh token. Without this, every start logs two warnings.
            .ConfigureWarnings(w => w.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning))
            .AddInterceptors(serviceProvider.GetRequiredService<AuditSaveChangesInterceptor>()));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtConfig>()
            .Bind(configuration.GetSection(JwtConfig.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<JwtConfig>, JwtConfigValidator>();

        services.AddSingleton<IPasswordHashingServices, PasswordHashingServices>();
        services.AddSingleton<IAccessTokenServices, JwtTokenServices>();

        return services;
    }

    /// <summary>Read when the first DbContext is created (at startup), so every configuration source has been applied.</summary>
    private static string ReadConnectionString(IConfiguration configuration)
    {
        var connectionString = configuration[GeneralConstants.DefaultConnectionStringKey];
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"'{GeneralConstants.DefaultConnectionStringKey}' is not configured " +
                "(set ConnectionStrings__DefaultConnection as an IIS environment variable or in user-secrets).");
        }

        return connectionString;
    }
}
