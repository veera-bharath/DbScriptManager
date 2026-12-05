namespace DbScriptManager.Api.Registrations;

/// <summary>Marker for classes discovered by <see cref="Extensions.RegisterExtensions"/>.</summary>
public interface IRegistration;

/// <summary>Adds services to the container.</summary>
public interface IWebApplicationBuilderRegistration : IRegistration
{
    void RegisterServices(WebApplicationBuilder builder);
}

/// <summary>Adds middleware and endpoints to the request pipeline.</summary>
public interface IWebApplicationRegistration : IRegistration
{
    void RegisterPipelineComponents(WebApplication app, IWebHostEnvironment env);
}
