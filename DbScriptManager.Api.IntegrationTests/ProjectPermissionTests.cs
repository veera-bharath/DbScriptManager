using System.Net;
using DbScriptManager.Api.IntegrationTests.Infrastructure;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Api.IntegrationTests;

/// <summary>Per-project rights, set by an Admin in the user screen, enforced for the web API and MCP alike.</summary>
public class ProjectPermissionTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task A_user_only_sees_and_changes_what_an_admin_granted()
    {
        var database = await ContentSeeder.CreateDatabaseAsync(factory.Admin);
        var script = await ContentSeeder.AddScriptAsync(factory.Admin, database.Id, "a");
        var client = await factory.CreateSignedInUserAsync(UserRole.User);
        var user = await CurrentUserAsync(client);

        Assert.DoesNotContain(await ProjectIdsAsync(client), id => id == database.ProjectId);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PostJsonAsync("/v1/Scripts/GetScriptById", new { id = script.Id })).StatusCode);

        var updated = await GrantAsync(user, new { projectId = database.ProjectId, canRead = true });
        Assert.Equal([database.ProjectName], updated.ProjectPermissions.Select(p => p.ProjectName));

        Assert.Contains(database.ProjectId, await ProjectIdsAsync(client));
        var release = await client.CallAsync<ReleaseResponse>("/v1/Releases/GetReleaseById", new { id = database.ReleaseId });
        Assert.Equal((true, false), (release.Access.CanRead, release.Access.CanUpdate));
        var denied = await client.PostJsonAsync("/v1/Scripts/UpdateScript",
            new { id = script.Id, name = "a", content = "SELECT 2;", version = script.Audit.Version });
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Contains("Ask an Admin", (await denied.ReadFailureAsync()).Message);

        await GrantAsync(await CurrentUserAsync(client), new { projectId = database.ProjectId, canUpdate = true });
        await client.CallAsync<ScriptResponse>("/v1/Scripts/UpdateScript",
            new { id = script.Id, name = "a", content = "SELECT 2;", version = script.Audit.Version });
    }

    [Fact]
    public async Task A_user_who_creates_a_project_may_do_everything_in_it_and_others_cant_see_it()
    {
        var owner = await factory.CreateSignedInUserAsync(UserRole.User);
        var other = await factory.CreateSignedInUserAsync(UserRole.User);

        var database = await ContentSeeder.CreateDatabaseAsync(owner);
        await ContentSeeder.AddScriptAsync(owner, database.Id, "a");

        Assert.DoesNotContain(database.ProjectId, await ProjectIdsAsync(other));
        var ownerAccess = (await CurrentUserAsync(owner)).ProjectPermissions.Single(p => p.ProjectId == database.ProjectId);
        Assert.True(ownerAccess is { CanCreate: true, CanRead: true, CanUpdate: true, CanDelete: true });
    }

    [Fact]
    public async Task An_llm_sees_only_the_projects_of_the_key_owner()
    {
        var hidden = await ContentSeeder.CreateDatabaseAsync(factory.Admin);
        var client = await factory.CreateSignedInUserAsync(UserRole.User);
        await using var mcp = await McpTestClient.ConnectAsync(factory, await McpTestClient.CreateApiKeyAsync(client));

        var projects = await mcp.CallAsync<List<ProjectSummaryResponse>>("list_projects", new { });
        var error = await mcp.CallExpectingErrorAsync("find", new { path = hidden.ProjectName });

        Assert.DoesNotContain(projects, p => p.Id == hidden.ProjectId);
        Assert.Contains("No project named", error);
    }

    private async Task<UserResponse> GrantAsync(UserResponse user, object permission) =>
        await factory.Admin.CallAsync<UserResponse>("/v1/Users/UpdateUser", new
        {
            id = user.Id,
            displayName = user.DisplayName,
            role = user.Role.ToString(),
            isActive = true,
            version = user.Audit.Version,
            projectPermissions = new[] { permission }
        });

    private static async Task<List<Guid>> ProjectIdsAsync(HttpClient client) =>
        (await client.CallAsync<List<ProjectSummaryResponse>>("/v1/Projects/GetAllProjects", new { }))
        .Select(p => p.Id).ToList();

    private async Task<UserResponse> CurrentUserAsync(HttpClient client)
    {
        var profile = await client.CallAsync<UserProfileResponse>("/v1/Auth/GetProfile");
        var users = await factory.Admin.CallAsync<List<UserResponse>>("/v1/Users/GetAllUsers");
        return users.Single(u => u.Id == profile.Id);
    }
}
