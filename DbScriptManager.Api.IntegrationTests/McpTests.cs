using System.Net;
using DbScriptManager.Api.IntegrationTests.Infrastructure;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Api.IntegrationTests;

/// <summary>The MCP server exercised through the real MCP client, signed in with a personal API key.</summary>
public class McpTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Lists_the_tools_with_read_only_and_destructive_hints()
    {
        var key = await McpTestClient.CreateApiKeyAsync(factory.Admin);
        await using var mcp = await McpTestClient.ConnectAsync(factory, key);

        var tools = (await mcp.ListToolsAsync()).ToDictionary(t => t.Name, t => t.ProtocolTool);

        Assert.Contains("find", tools.Keys);
        Assert.Contains("update_script", tools.Keys);
        Assert.True(tools["list_projects"].Annotations?.ReadOnlyHint);
        Assert.True(tools["delete_script"].Annotations?.DestructiveHint);
        Assert.DoesNotContain(tools.Keys, name => name.Contains("complete") || name.Contains("reopen"));
    }

    [Fact]
    public async Task An_llm_can_build_a_release_by_name_and_its_changes_are_attributed_to_mcp()
    {
        var key = await McpTestClient.CreateApiKeyAsync(factory.Admin);
        await using var mcp = await McpTestClient.ConnectAsync(factory, key);
        var projectName = $"Mcp {Guid.NewGuid():N}";

        var project = await mcp.CallAsync<ProjectResponse>("create_project", new { name = projectName });
        var release = await mcp.CallAsync<ReleaseResponse>("create_release", new { projectId = project.Id, name = "2.5.0" });
        await mcp.CallAsync<DatabaseResponse>("create_database", new { releaseId = release.Id, name = "AuthDB" });

        var path = await mcp.CallAsync<ContentPathResponse>("find", new { path = $"{projectName}/2.5.0/AuthDB" });
        var first = await mcp.CallAsync<ScriptResponse>("create_script",
            new { databaseId = path.DatabaseId, name = "Create table", content = "CREATE TABLE T (Id INT);" });
        await mcp.CallAsync<ScriptResponse>("create_script",
            new { databaseId = path.DatabaseId, name = "Prerequisite", content = "SELECT 1;", position = 1 });

        // Inserting at position 1 renumbered the first script, so its old version is stale: read, then update.
        var stale = await mcp.CallExpectingErrorAsync("update_script",
            new { scriptId = first.Id, version = first.Audit.Version, content = "SELECT 0;" });
        Assert.Contains("Read it again", stale);
        var current = await mcp.CallAsync<ScriptResponse>("get_script", new { scriptId = first.Id });
        await mcp.CallAsync<ScriptResponse>("update_script",
            new { scriptId = first.Id, version = current.Audit.Version, content = "CREATE TABLE T (Id INT PRIMARY KEY);" });

        var bundle = await mcp.CallAsync<BundleResponse>("get_bundle", new { databaseId = path.DatabaseId, environment = "QA" });
        Assert.Equal($"{projectName} 2.5.0 AuthDB QA.sql", bundle.FileName);
        Assert.Contains("1. Prerequisite - Start", bundle.Content);
        Assert.Contains("PRIMARY KEY", bundle.Content);

        var history = await factory.Admin.CallAsync<List<ScriptRevisionResponse>>("/v1/Scripts/GetScriptHistory", new { id = first.Id });
        Assert.Equal([2, 1], history.Select(h => h.RevisionNumber));
        Assert.All(history, h => Assert.Equal((ChangeSource.Mcp, ApiFactory.AdminUserName), (h.ChangeSource, h.ChangedBy)));
    }

    [Fact]
    public async Task Errors_reach_the_llm_with_a_useful_message()
    {
        var key = await McpTestClient.CreateApiKeyAsync(factory.Admin);
        await using var mcp = await McpTestClient.ConnectAsync(factory, key);
        var database = await ContentSeeder.CreateDatabaseAsync(factory.Admin);
        var script = await ContentSeeder.AddScriptAsync(factory.Admin, database.Id, "a");

        var wrongName = await mcp.CallExpectingErrorAsync("find", new { path = $"{database.ProjectName}/No such release" });
        Assert.Contains("Release 1.0", wrongName);

        await factory.Admin.CallAsync<ReleaseResponse>("/v1/Releases/CompleteRelease", new { id = database.ReleaseId });
        var frozen = await mcp.CallExpectingErrorAsync("update_script",
            new { scriptId = script.Id, version = script.Audit.Version, content = "SELECT 2;" });
        Assert.Contains("completed", frozen);
    }

    [Fact]
    public async Task Search_finds_scripts_by_their_sql()
    {
        var key = await McpTestClient.CreateApiKeyAsync(factory.Admin);
        await using var mcp = await McpTestClient.ConnectAsync(factory, key);
        var database = await ContentSeeder.CreateDatabaseAsync(factory.Admin);
        var marker = $"Column_{Guid.NewGuid():N}";
        await factory.Admin.CallAsync<ScriptResponse>("/v1/Scripts/CreateScript",
            new { databaseId = database.Id, name = "Add column", content = $"ALTER TABLE Users ADD {marker} INT;" });

        var results = await mcp.CallAsync<List<ScriptSearchResultResponse>>("search_scripts", new { query = marker });

        var hit = Assert.Single(results);
        Assert.Equal((database.Name, database.ProjectName), (hit.DatabaseName, hit.ProjectName));
    }

    [Fact]
    public async Task Mcp_requires_a_valid_api_key()
    {
        var anonymous = await factory.CreateHttpsClient().PostJsonAsync("/mcp", new { });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        await Assert.ThrowsAnyAsync<Exception>(() => McpTestClient.ConnectAsync(factory, "dsm_not-a-real-key"));
    }
}
