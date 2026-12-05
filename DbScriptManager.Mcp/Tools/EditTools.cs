using System.ComponentModel;
using DbScriptManager.Application.Services.Databases;
using DbScriptManager.Application.Services.Projects;
using DbScriptManager.Application.Services.Releases;
using DbScriptManager.Application.Services.Scripts;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using ModelContextProtocol.Server;

namespace DbScriptManager.Mcp.Tools;

/// <summary>
/// Tools that create and change content. Every change is recorded as made by the key's owner from MCP.
/// Completed releases reject all changes; only a person can reopen them, in the web app.
/// </summary>
[McpServerToolType]
public sealed class EditTools(
    IProjectServices projects,
    IReleaseServices releases,
    IDatabaseServices databases,
    IScriptServices scripts)
{
    [McpServerTool(Name = "create_project")]
    [Description("Creates a project. Project names are unique.")]
    public Task<ProjectResponse> CreateProject(
        [Description("Project name.")] string name,
        [Description("Optional description.")] string? description = null,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(() => projects.CreateProjectAsync(new CreateProjectRequest { Name = name, Description = description }, ct));

    [McpServerTool(Name = "create_release")]
    [Description("Creates a release (e.g. a version or sprint) in a project. Names are unique within the project.")]
    public Task<ReleaseResponse> CreateRelease(
        [Description("Project id.")] Guid projectId,
        [Description("Release name, e.g. '2.4.0' or 'Sprint 42'.")] string name,
        [Description("Optional description.")] string? description = null,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(() => releases.CreateReleaseAsync(
            new CreateReleaseRequest { ProjectId = projectId, Name = name, Description = description }, ct));

    [McpServerTool(Name = "create_database")]
    [Description("Adds a target database (a label such as 'AuthDB') to a release. Names are unique within the release.")]
    public Task<DatabaseResponse> CreateDatabase(
        [Description("Release id.")] Guid releaseId,
        [Description("Database name, e.g. 'AuthDB'.")] string name,
        [Description("Optional description.")] string? description = null,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(() => databases.CreateDatabaseAsync(
            new CreateDatabaseRequest { ReleaseId = releaseId, Name = name, Description = description }, ct));

    [McpServerTool(Name = "create_script")]
    [Description("Adds a SQL script to a database. It is appended at the end of the execution order unless a position is given.")]
    public Task<ScriptResponse> CreateScript(
        [Description("Database id.")] Guid databaseId,
        [Description("Short script name, e.g. 'Add Email column to Users'.")] string name,
        [Description("The SQL.")] string content,
        [Description("Optional description of what the script does and why.")] string? description = null,
        [Description("Optional 1-based position in the execution order.")] int? position = null,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(() => scripts.CreateScriptAsync(new CreateScriptRequest
        {
            DatabaseId = databaseId,
            Name = name,
            Content = content,
            Description = description,
            Position = position
        }, ct));

    [McpServerTool(Name = "update_script", Idempotent = true)]
    [Description("Changes a script's name, description and/or SQL. Pass the audit.version from get_script; if someone " +
        "changed the script since, the update is rejected and you should get_script again. Omitted fields stay unchanged.")]
    public Task<ScriptResponse> UpdateScript(
        [Description("Script id.")] Guid scriptId,
        [Description("audit.version from get_script.")] string version,
        [Description("New name, or omit to keep.")] string? name = null,
        [Description("New SQL, or omit to keep.")] string? content = null,
        [Description("New description, or omit to keep.")] string? description = null,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(async () =>
        {
            var current = await scripts.GetScriptByIdAsync(new IdRequest { Id = scriptId }, ct);
            return await scripts.UpdateScriptAsync(new UpdateScriptRequest
            {
                Id = scriptId,
                Version = version,
                Name = name ?? current.Name,
                Content = content ?? current.Content,
                Description = description ?? current.Description
            }, ct);
        });

    [McpServerTool(Name = "restore_script_revision", Idempotent = true)]
    [Description("Makes an older saved version of a script current again (name, description and SQL), e.g. to undo an edit. " +
        "The restore is saved as a new version, so it can be undone too. Pass the audit.version from get_script.")]
    public Task<ScriptResponse> RestoreScriptRevision(
        [Description("Script id.")] Guid scriptId,
        [Description("Revision number from get_script_history.")] int revisionNumber,
        [Description("audit.version from get_script.")] string version,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(() => scripts.RestoreScriptRevisionAsync(new RestoreScriptRevisionRequest
        {
            ScriptId = scriptId,
            RevisionNumber = revisionNumber,
            Version = version
        }, ct));

    [McpServerTool(Name = "reorder_scripts", Idempotent = true)]
    [Description("Sets the execution order of a database's scripts. The list must contain every script id of the database exactly once.")]
    public Task<List<ScriptSummaryResponse>> ReorderScripts(
        [Description("Database id.")] Guid databaseId,
        [Description("All script ids of the database, in the new order.")] Guid[] scriptIds,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(() => scripts.ReorderScriptsAsync(
            new ReorderScriptsRequest { DatabaseId = databaseId, ScriptIds = scriptIds }, ct));

    [McpServerTool(Name = "move_script", Idempotent = true)]
    [Description("Moves one script to a 1-based position in its database's execution order; the others shift.")]
    public Task<List<ScriptSummaryResponse>> MoveScript(
        [Description("Script id.")] Guid scriptId,
        [Description("New 1-based position (values past the end move it last).")] int position,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(async () =>
        {
            var script = await scripts.GetScriptByIdAsync(new IdRequest { Id = scriptId }, ct);
            var order = (await scripts.GetScriptsByDatabaseAsync(new IdRequest { Id = script.DatabaseId }, ct))
                .Select(s => s.Id)
                .Where(id => id != scriptId)
                .ToList();
            order.Insert(Math.Clamp(position - 1, 0, order.Count), scriptId);

            return await scripts.ReorderScriptsAsync(
                new ReorderScriptsRequest { DatabaseId = script.DatabaseId, ScriptIds = order }, ct);
        });
}
