using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace DbScriptManager.Api.Registrations;

/// <summary>Slows down password guessing: a fixed number of sign-in attempts per client IP per minute.</summary>
public class RateLimitingRegistration : IWebApplicationBuilderRegistration
{
    public const string LoginPolicy = "login";
    private const string AttemptsSetting = "Auth:LoginAttemptsPerMinute";
    private const int DefaultAttemptsPerMinute = 10;

    public void RegisterServices(WebApplicationBuilder builder)
    {
        builder.Services.AddRateLimiter(_ => { });
        builder.Services.AddOptions<RateLimiterOptions>().Configure<IConfiguration>(ConfigureLoginLimit);
    }

    private static void ConfigureLoginLimit(RateLimiterOptions options, IConfiguration configuration)
    {
        var attemptsPerMinute = configuration.GetValue(AttemptsSetting, DefaultAttemptsPerMinute);
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy(LoginPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = attemptsPerMinute, Window = TimeSpan.FromMinutes(1) }));
    }
}
