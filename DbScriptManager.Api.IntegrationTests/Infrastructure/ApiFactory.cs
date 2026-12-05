using System.Net.Http.Headers;
using System.Security.Cryptography;
using DbScriptManager.Infrastructure.Persistence;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DbScriptManager.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Hosts the real API against its own throwaway LocalDB database, migrated on start and dropped on dispose.
/// Exposes a signed-in Admin client and helpers to sign in other users.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminUserName = "admin";
    private const string BootstrapPassword = "Bootstrap-Pass-1";
    private const string AdminPassword = "Admin-Password-1";
    public const string UserPassword = "User-Password-1";
    public const string TemporaryPassword = "Temporary-Pass-1";

    private readonly string _databaseName = $"DbScriptManager_Tests_{Guid.NewGuid():N}";

    public HttpClient Admin { get; private set; } = null!;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // A stand-in for the built Angular app, so static file serving is tested without building the frontend.
        builder.UseWebRoot(Path.Combine(AppContext.BaseDirectory, "TestWebRoot"));
        builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] =
                $@"Server=(localdb)\MSSQLLocalDB;Database={_databaseName};Trusted_Connection=True;TrustServerCertificate=True",
            ["Database:MigrateOnStartup"] = "true",
            ["Auth:Jwt:SigningKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            ["Auth:BootstrapAdmin:UserName"] = AdminUserName,
            ["Auth:BootstrapAdmin:Password"] = BootstrapPassword,
            ["Auth:LoginAttemptsPerMinute"] = "100000"
        }));
    }

    public async ValueTask InitializeAsync() =>
        Admin = await SignInWithTemporaryPasswordAsync(AdminUserName, BootstrapPassword, AdminPassword);

    public override async ValueTask DisposeAsync()
    {
        await using (var scope = Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ApplicationDBContext>().Database.EnsureDeletedAsync();
        }

        await base.DisposeAsync();
    }

    /// <summary>HTTPS base address so the Secure refresh-token cookie is kept and sent.</summary>
    public HttpClient CreateHttpsClient(bool handleCookies = true) => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = handleCookies
    });

    public async Task<HttpClient> SignInAsync(string userName, string password)
    {
        var client = CreateHttpsClient();
        var session = await client.CallAsync<AuthResponse>("/v1/Auth/Login", new { userName, password });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        return client;
    }

    /// <summary>Creates a user through the admin API and signs them in with their own password.</summary>
    public async Task<HttpClient> CreateSignedInUserAsync(UserRole role)
    {
        var userName = await CreateUserAsync(role);
        return await SignInWithTemporaryPasswordAsync(userName, TemporaryPassword, UserPassword);
    }

    public async Task<string> CreateUserAsync(UserRole role)
    {
        var userName = $"user-{Guid.NewGuid():N}"[..20];
        await Admin.CallAsync<UserResponse>("/v1/Users/CreateUser", new
        {
            userName,
            displayName = $"Test {role}",
            role = role.ToString(),
            temporaryPassword = TemporaryPassword
        });
        return userName;
    }

    private async Task<HttpClient> SignInWithTemporaryPasswordAsync(string userName, string temporary, string newPassword)
    {
        var client = await SignInAsync(userName, temporary);
        var session = await client.CallAsync<AuthResponse>(
            "/v1/Auth/ChangePassword", new { currentPassword = temporary, newPassword });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        return client;
    }
}
