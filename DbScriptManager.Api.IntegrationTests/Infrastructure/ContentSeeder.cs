using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Api.IntegrationTests.Infrastructure;

/// <summary>Creates uniquely named content so tests sharing one database don't collide.</summary>
internal static class ContentSeeder
{
    public static async Task<DatabaseResponse> CreateDatabaseAsync(HttpClient client)
    {
        var project = await client.CallAsync<ProjectResponse>(
            "/v1/Projects/CreateProject", new { name = $"Project {Guid.NewGuid():N}", description = "test" });
        var release = await client.CallAsync<ReleaseResponse>(
            "/v1/Releases/CreateRelease", new { projectId = project.Id, name = "Release 1.0" });
        return await client.CallAsync<DatabaseResponse>(
            "/v1/Databases/CreateDatabase", new { releaseId = release.Id, name = "AuthDB" });
    }

    public static Task<ScriptResponse> AddScriptAsync(HttpClient client, Guid databaseId, string name, int? position = null) =>
        client.CallAsync<ScriptResponse>(
            "/v1/Scripts/CreateScript", new { databaseId, name, content = $"-- {name}\nSELECT 1;", position });
}
