using System.Text.Json;
using System.Text.Json.Serialization;
using DbScriptManager.Domain.Constants;
using DbScriptManager.Mcp.Tools;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;

namespace DbScriptManager.Mcp;

/// <summary>
/// The MCP server: a second front door to the same Application services the web API uses,
/// so every rule (validation, completed releases, versions, audit) applies to LLM changes too.
/// </summary>
public static class McpServerSetup
{
    public const string AllowDestructiveToolsSetting = "Mcp:AllowDestructiveTools";

    private const string Instructions = """
        DbScriptManager stores SQL scripts for deployments. It never runs them and never connects to the target databases.
        Content is a hierarchy: Project → Release (e.g. a version or sprint) → Database (a label such as AuthDB) → Scripts in execution order.
        - Use `find` with names ('Project/Release/Database') to get ids, or the list_* tools to browse.
        - get_script returns audit.version; pass it to update_script. A rejected update means someone else changed it: get_script again.
        - Releases with status Completed are frozen: their databases and scripts can't be changed. Only a person can reopen them in the web app.
        - You see only the projects your user may read. access (canCreate/canUpdate/canDelete) on projects, releases and databases says what you may change there; a "permission" error means an Admin must grant it.
        - To undo an edit: get_script_history, compare with get_script_revision, then restore_script_revision (saved as a new version).
        - get_bundle returns the combined deployable file in the team's standard Start/End delimiter format.
        Every change is recorded with your user name and source "Mcp" in the script history and audit log.
        """;

    /// <summary>Enums as text ("Completed", not 1) so the LLM reads them correctly.</summary>
    private static readonly JsonSerializerOptions ToolJson = new(McpJsonUtilities.DefaultOptions)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static IServiceCollection AddScriptManagerMcp(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddMcpServer(options =>
            {
                options.ServerInfo = new Implementation { Name = "dbscriptmanager", Version = "1.0" };
                options.ServerInstructions = Instructions;
            })
            .WithHttpTransport(options => options.Stateless = true)
            .WithTools(ToolTypes(configuration), ToolJson);

        return services;
    }

    /// <summary>Mounts the server at /mcp. Callers must be signed in (API key or JWT).</summary>
    public static IEndpointConventionBuilder MapScriptManagerMcp(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapMcp(GeneralConstants.McpPath).RequireAuthorization();

    private static IEnumerable<Type> ToolTypes(IConfiguration configuration)
    {
        yield return typeof(BrowseTools);
        yield return typeof(EditTools);

        if (configuration.GetValue(AllowDestructiveToolsSetting, defaultValue: true))
        {
            yield return typeof(DeleteTools);
        }
    }
}
