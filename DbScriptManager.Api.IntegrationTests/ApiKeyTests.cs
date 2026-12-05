using System.Net;
using DbScriptManager.Api.IntegrationTests.Infrastructure;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Api.IntegrationTests;

public class ApiKeyTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private HttpClient ClientWithKey(string key)
    {
        var client = factory.CreateHttpsClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", key);
        return client;
    }

    [Fact]
    public async Task A_key_signs_requests_in_as_its_owner()
    {
        var user = await factory.CreateSignedInUserAsync(UserRole.User);
        var created = await user.CallAsync<CreatedApiKeyResponse>("/v1/ApiKeys/CreateApiKey", new { name = "laptop" });

        var profile = await ClientWithKey(created.Key).CallAsync<UserProfileResponse>("/v1/Auth/GetProfile");

        Assert.StartsWith("dsm_", created.Key);
        Assert.Equal(created.Key[..12], created.ApiKey.Prefix);
        Assert.Equal(UserRole.User, profile.Role);
    }

    [Fact]
    public async Task Keys_list_without_the_secret_and_revoked_keys_stop_working()
    {
        var user = await factory.CreateSignedInUserAsync(UserRole.User);
        var created = await user.CallAsync<CreatedApiKeyResponse>("/v1/ApiKeys/CreateApiKey", new { name = "ci" });

        var listed = Assert.Single(await user.CallAsync<List<ApiKeyResponse>>("/v1/ApiKeys/GetMyApiKeys"));
        Assert.Equal("ci", listed.Name);

        await user.CallAsync<bool>("/v1/ApiKeys/RevokeApiKey", new { id = created.ApiKey.Id });

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await ClientWithKey(created.Key).PostJsonAsync("/v1/Projects/GetAllProjects")).StatusCode);
    }

    [Fact]
    public async Task A_key_cannot_manage_keys()
    {
        var key = await McpTestClient.CreateApiKeyAsync(factory.Admin);

        var response = await ClientWithKey(key).PostJsonAsync("/v1/ApiKeys/CreateApiKey", new { name = "escalation" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Users_cannot_revoke_someone_elses_key()
    {
        var owner = await factory.CreateSignedInUserAsync(UserRole.User);
        var other = await factory.CreateSignedInUserAsync(UserRole.User);
        var created = await owner.CallAsync<CreatedApiKeyResponse>("/v1/ApiKeys/CreateApiKey", new { name = "mine" });

        var response = await other.PostJsonAsync("/v1/ApiKeys/RevokeApiKey", new { id = created.ApiKey.Id });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Deactivating_the_owner_disables_the_key()
    {
        var userClient = await factory.CreateSignedInUserAsync(UserRole.User);
        var key = await McpTestClient.CreateApiKeyAsync(userClient);
        var profile = await userClient.CallAsync<UserProfileResponse>("/v1/Auth/GetProfile");
        var user = (await factory.Admin.CallAsync<List<UserResponse>>("/v1/Users/GetAllUsers")).Single(u => u.Id == profile.Id);

        await factory.Admin.CallAsync<UserResponse>("/v1/Users/UpdateUser", new
        {
            id = user.Id, displayName = user.DisplayName, role = user.Role.ToString(), isActive = false, version = user.Audit.Version
        });

        Assert.Equal(HttpStatusCode.Unauthorized, (await ClientWithKey(key).PostJsonAsync("/v1/Projects/GetAllProjects")).StatusCode);
    }
}
