using DbScriptManager.Mcp;

namespace DbScriptManager.Api.Registrations;

/// <summary>MCP server for LLM clients; its endpoint is mapped by <see cref="MvcWebAppRegistration"/>.</summary>
public class McpRegistration : IWebApplicationBuilderRegistration
{
    public void RegisterServices(WebApplicationBuilder builder) =>
        builder.Services.AddScriptManagerMcp(builder.Configuration);
}
