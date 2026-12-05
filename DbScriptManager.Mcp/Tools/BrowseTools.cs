using System.ComponentModel;
using DbScriptManager.Application.Services.Bundles;
using DbScriptManager.Application.Services.Databases;
using DbScriptManager.Application.Services.Navigation;
using DbScriptManager.Application.Services.Projects;
using DbScriptManager.Application.Services.Releases;
using DbScriptManager.Application.Services.Scripts;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using ModelContextProtocol.Server;

namespace DbScriptManager.Mcp.Tools;

/// <summary>Read-only tools: browse, find, search, read scripts and the combined file.</summary>
[McpServerToolType]
public sealed class BrowseTools(
    IProjectServices projects,
    IReleaseServices releases,
    IDatabaseServices databases,
    IScriptServices scripts,
    IBundleServices bundles,
    IContentPathServices paths,
    IScriptSearchServices search)
{
    /// <summary>Large bundles are cut so they don't flood the LLM's context.</summary>
    public const int MaxBundleCharacters = 200_000;

    [McpServerTool(Name = "list_projects", ReadOnly = true, Idempotent = true)]
    [Description("Lists projects (optionally filtered by text in name or description), with their release counts.")]
    public Task<List<ProjectSummaryResponse>> ListProjects(
        [Description("Optional text to filter projects by name or description.")] string? search = null,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(() => projects.GetAllProjectsAsync(new SearchRequest { Search = search }, ct));

    [McpServerTool(Name = "list_releases", ReadOnly = true, Idempotent = true)]
    [Description("Lists the releases of a project, newest first, with status (Draft or Completed) and database counts.")]
    public Task<List<ReleaseSummaryResponse>> ListReleases(
        [Description("Project id.")] Guid projectId,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(() => releases.GetReleasesByProjectAsync(new IdRequest { Id = projectId }, ct));

    [McpServerTool(Name = "list_databases", ReadOnly = true, Idempotent = true)]
    [Description("Lists the target databases (e.g. AuthDB) of a release, with script counts.")]
    public Task<List<DatabaseSummaryResponse>> ListDatabases(
        [Description("Release id.")] Guid releaseId,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(() => databases.GetDatabasesByReleaseAsync(new IdRequest { Id = releaseId }, ct));

    [McpServerTool(Name = "list_scripts", ReadOnly = true, Idempotent = true)]
    [Description("Lists a database's scripts in execution order (name, description, order) without their SQL. Use get_script for the SQL.")]
    public Task<List<ScriptSummaryResponse>> ListScripts(
        [Description("Database id.")] Guid databaseId,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(() => scripts.GetScriptsByDatabaseAsync(new IdRequest { Id = databaseId }, ct));

    [McpServerTool(Name = "get_script", ReadOnly = true, Idempotent = true)]
    [Description("Gets one script including its SQL and audit.version (needed by update_script).")]
    public Task<ScriptResponse> GetScript(
        [Description("Script id.")] Guid scriptId,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(() => scripts.GetScriptByIdAsync(new IdRequest { Id = scriptId }, ct));

    [McpServerTool(Name = "find", ReadOnly = true, Idempotent = true)]
    [Description("Resolves names to ids. Path is 'Project', 'Project/Release', 'Project/Release/Database' or " +
        "'Project/Release/Database/Script'. If a name doesn't match, the error lists the names that exist.")]
    public Task<ContentPathResponse> Find(
        [Description("Slash-separated path of names, e.g. 'E-Commerce/Release 2.4.0/AuthDB'.")] string path,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(() => paths.ResolvePathAsync(new ContentPathRequest { Path = path }, ct));

    [McpServerTool(Name = "search_scripts", ReadOnly = true, Idempotent = true)]
    [Description("Finds scripts whose name, description or SQL contains the text, with the project/release/database they belong to.")]
    public Task<List<ScriptSearchResultResponse>> SearchScripts(
        [Description("Text to look for, e.g. a table or column name.")] string query,
        [Description("Optional project id to limit the search.")] Guid? projectId = null,
        [Description("Maximum results (1-100, default 25).")] int maxResults = 25,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(() => search.SearchScriptsAsync(
            new SearchScriptsRequest { Query = query, ProjectId = projectId, MaxResults = maxResults }, ct));

    [McpServerTool(Name = "get_bundle", ReadOnly = true, Idempotent = true)]
    [Description("Gets all scripts of a database in execution order, joined into one deployable .sql file with the team's " +
        "standard Start/End delimiters, plus the suggested file name.")]
    public Task<BundleResponse> GetBundle(
        [Description("Database id.")] Guid databaseId,
        [Description("Optional environment label for the file name, e.g. DEV, QA or PROD.")] string? environment = null,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(async () => Limit(await bundles.GetBundleAsync(
            new BundleRequest { DatabaseId = databaseId, Environment = environment }, ct)));

    [McpServerTool(Name = "get_script_history", ReadOnly = true, Idempotent = true)]
    [Description("Lists the saved versions of a script, newest first: who changed it, when, and from where (Ui, Api or Mcp).")]
    public Task<List<ScriptRevisionResponse>> GetScriptHistory(
        [Description("Script id.")] Guid scriptId,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(() => scripts.GetScriptHistoryAsync(new IdRequest { Id = scriptId }, ct));

    [McpServerTool(Name = "get_script_revision", ReadOnly = true, Idempotent = true)]
    [Description("Returns one saved version of a script, including its SQL, e.g. to see what changed or what to restore.")]
    public Task<ScriptRevisionDetailResponse> GetScriptRevision(
        [Description("Script id.")] Guid scriptId,
        [Description("Revision number from get_script_history.")] int revisionNumber,
        CancellationToken ct = default) =>
        ToolCall.RunAsync(() => scripts.GetScriptRevisionAsync(
            new ScriptRevisionRequest { ScriptId = scriptId, RevisionNumber = revisionNumber }, ct));

    private static BundleResponse Limit(BundleResponse bundle) =>
        bundle.Content.Length <= MaxBundleCharacters
            ? bundle
            : new BundleResponse
            {
                FileName = bundle.FileName,
                Content = bundle.Content[..MaxBundleCharacters] +
                    $"\n\n-- [Truncated: the file is {bundle.Content.Length} characters. Read individual scripts with get_script.]"
            };
}
