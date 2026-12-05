using DbScriptManager.Infrastructure;
using DbScriptManager.Infrastructure.Persistence;

namespace DbScriptManager.Api.Registrations;

public class DbRegistration : IWebApplicationBuilderRegistration
{
    public void RegisterServices(WebApplicationBuilder builder)
    {
        builder.Services.AddPersistence();
        builder.Services.AddHealthChecks().AddDbContextCheck<ApplicationDBContext>();
    }
}
