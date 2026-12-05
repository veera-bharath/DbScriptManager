using System.Net;
using DbScriptManager.Api.IntegrationTests.Infrastructure;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Api.IntegrationTests;

public class ReleaseAndAccountTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Regular_users_cannot_complete_releases()
    {
        var user = await factory.CreateSignedInUserAsync(UserRole.User);
        var database = await ContentSeeder.CreateDatabaseAsync(user);

        var response = await user.PostJsonAsync("/v1/Releases/CompleteRelease", new { id = database.ReleaseId });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Completed_release_is_frozen_until_reopened()
    {
        var manager = await factory.CreateSignedInUserAsync(UserRole.ReleaseManager);
        var database = await ContentSeeder.CreateDatabaseAsync(manager);
        var script = await ContentSeeder.AddScriptAsync(manager, database.Id, "a");

        var completed = await manager.CallAsync<ReleaseResponse>("/v1/Releases/CompleteRelease", new { id = database.ReleaseId });
        Assert.Equal(ReleaseStatus.Completed, completed.Status);

        await AssertConflictAsync(manager.PostJsonAsync("/v1/Scripts/CreateScript",
            new { databaseId = database.Id, name = "b", content = "SELECT 1;" }));
        await AssertConflictAsync(manager.PostJsonAsync("/v1/Scripts/UpdateScript",
            new { id = script.Id, name = "a", content = "SELECT 2;", version = script.Audit.Version }));
        await AssertConflictAsync(manager.PostJsonAsync("/v1/Projects/DeleteProject", new { id = database.ProjectId }));
        await manager.CallAsync<BundleResponse>("/v1/Databases/GetBundle", new { databaseId = database.Id });

        var reopened = await manager.CallAsync<ReleaseResponse>("/v1/Releases/ReopenRelease", new { id = database.ReleaseId });
        Assert.Equal(ReleaseStatus.Draft, reopened.Status);
        await ContentSeeder.AddScriptAsync(manager, database.Id, "b");
    }

    [Fact]
    public async Task Deactivated_user_is_rejected_immediately()
    {
        var client = await factory.CreateSignedInUserAsync(UserRole.User);
        var user = await CurrentUserAsync(client);

        await factory.Admin.CallAsync<UserResponse>("/v1/Users/UpdateUser", new
        {
            id = user.Id, displayName = user.DisplayName, role = user.Role.ToString(), isActive = false, version = user.Audit.Version
        });

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostJsonAsync("/v1/Projects/GetAllProjects")).StatusCode);
    }

    [Fact]
    public async Task Imports_a_legacy_backup()
    {
        var projectName = $"Legacy {Guid.NewGuid():N}";
        var backup = new
        {
            version = 1,
            data = new
            {
                projects = new[] { new { id = "p1", name = projectName } },
                releases = new[] { new { id = "r1", projectId = "p1", name = "Sprint 42" } },
                databases = new[] { new { id = "d1", releaseId = "r1", name = "AuthDB" } },
                scripts = new[] { new { id = "s1", dbId = "d1", name = "First", content = "SELECT 1;", order = 1 } }
            }
        };

        var result = await factory.Admin.CallAsync<ImportResultResponse>("/v1/Imports/ImportLegacyBackup", backup);

        Assert.Equal((1, 1, 1, 1), (result.Projects, result.Releases, result.Databases, result.Scripts));
    }

    private async Task<UserResponse> CurrentUserAsync(HttpClient client)
    {
        var profile = await client.CallAsync<UserProfileResponse>("/v1/Auth/GetProfile");
        var users = await factory.Admin.CallAsync<List<UserResponse>>("/v1/Users/GetAllUsers");
        return users.Single(u => u.Id == profile.Id);
    }

    private static async Task AssertConflictAsync(Task<HttpResponseMessage> request) =>
        Assert.Equal(HttpStatusCode.Conflict, (await request).StatusCode);
}
