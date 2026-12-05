using System.Net;
using System.Net.Http.Headers;
using DbScriptManager.Api.IntegrationTests.Infrastructure;
using DbScriptManager.Domain.Entities;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Api.IntegrationTests;

public class AuthTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string RefreshCookieName = "dsm_refresh";

    [Fact]
    public async Task Requests_without_a_token_are_rejected()
    {
        var response = await factory.CreateHttpsClient().PostJsonAsync("/v1/Projects/GetAllProjects");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Wrong_password_is_rejected_with_a_response_model()
    {
        var response = await factory.CreateHttpsClient().PostJsonAsync(
            "/v1/Auth/Login", new { userName = ApiFactory.AdminUserName, password = "not-the-password" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var failure = await response.ReadFailureAsync();
        Assert.False(failure.Success);
        Assert.Equal(401, failure.ResponseCode);
    }

    [Fact]
    public async Task Temporary_password_only_allows_changing_the_password()
    {
        var userName = await factory.CreateUserAsync(UserRole.User);
        var client = await factory.SignInAsync(userName, ApiFactory.TemporaryPassword);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostJsonAsync("/v1/Projects/GetAllProjects")).StatusCode);
        var profile = await client.CallAsync<UserProfileResponse>("/v1/Auth/GetProfile");
        Assert.True(profile.MustChangePassword);

        var session = await client.CallAsync<AuthResponse>("/v1/Auth/ChangePassword",
            new { currentPassword = ApiFactory.TemporaryPassword, newPassword = ApiFactory.UserPassword });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);

        Assert.False(session.User.MustChangePassword);
        Assert.Equal(HttpStatusCode.OK, (await client.PostJsonAsync("/v1/Projects/GetAllProjects")).StatusCode);
    }

    [Fact]
    public async Task Account_locks_after_repeated_wrong_passwords()
    {
        var userName = await factory.CreateUserAsync(UserRole.User);
        var client = factory.CreateHttpsClient();

        for (var i = 0; i < User.MaxFailedLogins; i++)
        {
            await client.PostJsonAsync("/v1/Auth/Login", new { userName, password = "wrong-password" });
        }

        var response = await client.PostJsonAsync("/v1/Auth/Login", new { userName, password = ApiFactory.TemporaryPassword });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("locked", (await response.ReadFailureAsync()).Message);
    }

    [Fact]
    public async Task Refresh_rotates_the_token_and_reuse_revokes_the_whole_session()
    {
        var userName = await factory.CreateUserAsync(UserRole.User);
        var client = factory.CreateHttpsClient(handleCookies: false);
        var login = await client.PostJsonAsync("/v1/Auth/Login", new { userName, password = ApiFactory.TemporaryPassword });
        var firstToken = ReadRefreshCookie(login);

        var refreshed = await RefreshAsync(client, firstToken);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var secondToken = ReadRefreshCookie(refreshed);
        Assert.NotEqual(firstToken, secondToken);

        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(client, firstToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(client, secondToken)).StatusCode);
    }

    [Fact]
    public async Task Refresh_cookie_is_http_only_secure_and_strict()
    {
        var response = await factory.CreateHttpsClient(handleCookies: false).PostJsonAsync(
            "/v1/Auth/Login", new { userName = await factory.CreateUserAsync(UserRole.User), password = ApiFactory.TemporaryPassword });

        var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith(RefreshCookieName));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/v1/Auth", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Only_admins_can_manage_users()
    {
        var user = await factory.CreateSignedInUserAsync(UserRole.ReleaseManager);

        Assert.Equal(HttpStatusCode.Forbidden, (await user.PostJsonAsync("/v1/Users/GetAllUsers")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await factory.Admin.PostJsonAsync("/v1/Users/GetAllUsers")).StatusCode);
    }

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient client, string refreshToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/v1/Auth/Refresh");
        request.Headers.Add("Cookie", $"{RefreshCookieName}={refreshToken}");
        return client.SendAsync(request);
    }

    private static string ReadRefreshCookie(HttpResponseMessage response)
    {
        var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith(RefreshCookieName));
        return cookie.Split(';')[0][(RefreshCookieName.Length + 1)..];
    }
}
