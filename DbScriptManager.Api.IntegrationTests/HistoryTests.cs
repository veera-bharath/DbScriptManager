using System.Net;
using DbScriptManager.Api.IntegrationTests.Infrastructure;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Api.IntegrationTests;

public class HistoryTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private HttpClient Admin => factory.Admin;

    [Fact]
    public async Task An_old_version_can_be_read_and_restored_as_a_new_version()
    {
        var database = await ContentSeeder.CreateDatabaseAsync(Admin);
        var created = await ContentSeeder.AddScriptAsync(Admin, database.Id, "a");
        var edited = await Admin.CallAsync<ScriptResponse>("/v1/Scripts/UpdateScript",
            new { id = created.Id, name = "a renamed", content = "SELECT 'edited';", version = created.Audit.Version });

        var first = await Admin.CallAsync<ScriptRevisionDetailResponse>(
            "/v1/Scripts/GetScriptRevision", new { scriptId = created.Id, revisionNumber = 1 });
        Assert.Equal((created.Name, created.Content), (first.Name, first.Content));

        var restored = await Admin.CallAsync<ScriptResponse>("/v1/Scripts/RestoreScriptRevision",
            new { scriptId = created.Id, revisionNumber = 1, version = edited.Audit.Version });
        Assert.Equal((created.Name, created.Content), (restored.Name, restored.Content));

        var history = await Admin.CallAsync<List<ScriptRevisionResponse>>("/v1/Scripts/GetScriptHistory", new { id = created.Id });
        Assert.Equal([3, 2, 1], history.Select(h => h.RevisionNumber));
        Assert.Equal(1, history[0].RestoredFromRevision);
        Assert.Equal(ChangeSource.Api, history[0].ChangeSource);

        var stale = await Admin.PostJsonAsync("/v1/Scripts/RestoreScriptRevision",
            new { scriptId = created.Id, revisionNumber = 2, version = edited.Audit.Version });
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
    }

    [Fact]
    public async Task The_audit_log_names_what_changed_and_is_admin_only()
    {
        var database = await ContentSeeder.CreateDatabaseAsync(Admin);
        var name = $"Audited {Guid.NewGuid():N}";
        var script = await ContentSeeder.AddScriptAsync(Admin, database.Id, name);
        await Admin.CallAsync<ScriptResponse>("/v1/Scripts/UpdateScript",
            new { id = script.Id, name, content = "SELECT 2;", version = script.Audit.Version });

        var page = await Admin.CallAsync<AuditLogPageResponse>(
            "/v1/AuditLog/GetAuditLog", new { search = name, entityType = "Script", pageSize = 10 });

        Assert.Equal(2, page.TotalCount);
        Assert.Equal([AuditAction.Updated, AuditAction.Created], page.Items.Select(e => e.Action));
        Assert.Equal(["Content"], page.Items[0].Changed);
        Assert.All(page.Items, e => Assert.Equal((script.Id, ApiFactory.AdminUserName), (e.EntityId, e.Actor)));

        var user = await factory.CreateSignedInUserAsync(UserRole.ReleaseManager);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.PostJsonAsync("/v1/AuditLog/GetAuditLog", new { })).StatusCode);
    }

    [Fact]
    public async Task An_llm_can_undo_its_edit_by_restoring_the_previous_version()
    {
        var key = await McpTestClient.CreateApiKeyAsync(Admin);
        await using var mcp = await McpTestClient.ConnectAsync(factory, key);
        var database = await ContentSeeder.CreateDatabaseAsync(Admin);
        var script = await ContentSeeder.AddScriptAsync(Admin, database.Id, "a");
        var edited = await mcp.CallAsync<ScriptResponse>("update_script",
            new { scriptId = script.Id, version = script.Audit.Version, content = "DROP TABLE Users;" });

        var previous = await mcp.CallAsync<ScriptRevisionDetailResponse>(
            "get_script_revision", new { scriptId = script.Id, revisionNumber = 1 });
        var undone = await mcp.CallAsync<ScriptResponse>("restore_script_revision",
            new { scriptId = script.Id, revisionNumber = previous.RevisionNumber, version = edited.Audit.Version });

        Assert.Equal(script.Content, undone.Content);
    }
}
