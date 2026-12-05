using System.Net;
using DbScriptManager.Api.IntegrationTests.Infrastructure;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Api.IntegrationTests;

public class ContentTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private HttpClient Client => factory.Admin;

    [Fact]
    public async Task Scripts_keep_their_order_and_bundle_into_one_file()
    {
        var database = await ContentSeeder.CreateDatabaseAsync(Client);
        await ContentSeeder.AddScriptAsync(Client, database.Id, "Create tables");
        await ContentSeeder.AddScriptAsync(Client, database.Id, "Seed data");
        await ContentSeeder.AddScriptAsync(Client, database.Id, "Prerequisites", position: 1);

        var scripts = await Client.CallAsync<List<ScriptSummaryResponse>>("/v1/Scripts/GetScriptsByDatabase", new { id = database.Id });
        Assert.Equal(["Prerequisites", "Create tables", "Seed data"], scripts.Select(s => s.Name));

        var reversed = scripts.Select(s => s.Id).Reverse().ToArray();
        var reordered = await Client.CallAsync<List<ScriptSummaryResponse>>(
            "/v1/Scripts/ReorderScripts", new { databaseId = database.Id, scriptIds = reversed });
        Assert.Equal(["Seed data", "Create tables", "Prerequisites"], reordered.Select(s => s.Name));
        Assert.Equal([1, 2, 3], reordered.Select(s => s.SortOrder));

        var bundle = await Client.CallAsync<BundleResponse>(
            "/v1/Databases/GetBundle", new { databaseId = database.Id, environment = "PROD" });
        Assert.Equal($"{database.ProjectName} Release 1.0 AuthDB PROD.sql", bundle.FileName);
        Assert.StartsWith("------------------------\n1. Seed data - Start\n", bundle.Content);
        Assert.Contains("3. Prerequisites - Start", bundle.Content);
    }

    [Fact]
    public async Task Deleting_a_database_hides_its_scripts()
    {
        var database = await ContentSeeder.CreateDatabaseAsync(Client);
        var script = await ContentSeeder.AddScriptAsync(Client, database.Id, "a");

        await Client.CallAsync<bool>("/v1/Databases/DeleteDatabase", new { id = database.Id });

        Assert.Equal(HttpStatusCode.NotFound, (await Client.PostJsonAsync("/v1/Databases/GetDatabaseById", new { id = database.Id })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.PostJsonAsync("/v1/Scripts/GetScriptById", new { id = script.Id })).StatusCode);
    }

    [Fact]
    public async Task Updating_with_a_stale_version_is_a_conflict()
    {
        var database = await ContentSeeder.CreateDatabaseAsync(Client);
        var original = await ContentSeeder.AddScriptAsync(Client, database.Id, "a");

        var update = new { id = original.Id, name = "a", content = "SELECT 2;", version = original.Audit.Version };
        var first = await Client.CallAsync<ScriptResponse>("/v1/Scripts/UpdateScript", update);
        var second = await Client.PostJsonAsync("/v1/Scripts/UpdateScript", update);

        Assert.NotEqual(original.Audit.Version, first.Audit.Version);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Changes_are_attributed_to_the_signed_in_user_in_utc()
    {
        var database = await ContentSeeder.CreateDatabaseAsync(Client);
        var script = await ContentSeeder.AddScriptAsync(Client, database.Id, "a");

        Assert.Equal(ApiFactory.AdminUserName, script.Audit.CreatedBy);
        Assert.Equal(DateTimeKind.Utc, script.Audit.Created.Kind);
    }

    [Fact]
    public async Task Duplicate_project_names_are_rejected()
    {
        var name = $"Duplicate {Guid.NewGuid():N}";
        await Client.CallAsync<ProjectResponse>("/v1/Projects/CreateProject", new { name });

        var response = await Client.PostJsonAsync("/v1/Projects/CreateProject", new { name });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_input_returns_field_errors()
    {
        var response = await Client.PostJsonAsync("/v1/Projects/CreateProject", new { name = " " });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var failure = await response.ReadFailureAsync();
        Assert.Contains("Name", failure.Errors!.Keys);
    }

    [Fact]
    public async Task Unknown_ids_return_not_found()
    {
        var response = await Client.PostJsonAsync("/v1/Releases/GetReleasesByProject", new { id = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
