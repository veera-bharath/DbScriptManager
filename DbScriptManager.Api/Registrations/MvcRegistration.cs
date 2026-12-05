using System.Text.Json.Serialization;
using DbScriptManager.Api.Class;
using DbScriptManager.Api.ExceptionHandling;
using DbScriptManager.Application;
using DbScriptManager.Infrastructure;

namespace DbScriptManager.Api.Registrations;

public class MvcRegistration : IWebApplicationBuilderRegistration
{
    private static readonly TimeSpan HstsMaxAge = TimeSpan.FromDays(365);

    public void RegisterServices(WebApplicationBuilder builder)
    {
        builder.WebHost.ConfigureKestrel(server => server.AddServerHeader = false);
        builder.Services.AddHsts(options =>
        {
            options.MaxAge = HstsMaxAge;
            options.IncludeSubDomains = true;
        });

        builder.Services.AddExceptionHandler<AppExceptionHandler>();
        builder.Services
            .AddControllers(options => options.Filters.Add<ValidateModelAttribute>())
            .ConfigureApiBehaviorOptions(options => options.SuppressModelStateInvalidFilter = true)
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        builder.Services.AddApplication(builder.Configuration);
        builder.Services.AddInfrastructure(builder.Configuration);
    }
}
