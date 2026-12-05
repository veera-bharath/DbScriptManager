using System.ComponentModel;
using DbScriptManager.Application.Services.Databases;
using DbScriptManager.Application.Services.Releases;
using DbScriptManager.Application.Services.Scripts;
using DbScriptManager.SharedKernel.Model.Request;
using ModelContextProtocol.Server;

namespace DbScriptManager.Mcp.Tools;

/// <summary>
/// Destructive tools, so MCP clients ask the user before running them. Deletes are soft (an admin can restore),
/// and the whole class can be switched off with Mcp:AllowDestructiveTools = false.
/// </summary>
[McpServerToolType]
public sealed class DeleteTools(IReleaseServices releases, IDatabaseServices databases, IScriptServices scripts)
{
    [McpServerTool(Name = "delete_script", Destructive = true)]
    [Description("Deletes a script; the remaining scripts are renumbered.")]
    public Task<string> DeleteScript([Description("Script id.")] Guid scriptId, CancellationToken ct = default) =>
        ToolCall.RunAsync(() => scripts.DeleteScriptAsync(new IdRequest { Id = scriptId }, ct), "Script deleted.");

    [McpServerTool(Name = "delete_database", Destructive = true)]
    [Description("Deletes a target database and all its scripts.")]
    public Task<string> DeleteDatabase([Description("Database id.")] Guid databaseId, CancellationToken ct = default) =>
        ToolCall.RunAsync(() => databases.DeleteDatabaseAsync(new IdRequest { Id = databaseId }, ct), "Database and its scripts deleted.");

    [McpServerTool(Name = "delete_release", Destructive = true)]
    [Description("Deletes a release with all its databases and scripts. Completed releases can't be deleted.")]
    public Task<string> DeleteRelease([Description("Release id.")] Guid releaseId, CancellationToken ct = default) =>
        ToolCall.RunAsync(() => releases.DeleteReleaseAsync(new IdRequest { Id = releaseId }, ct), "Release deleted.");
}
