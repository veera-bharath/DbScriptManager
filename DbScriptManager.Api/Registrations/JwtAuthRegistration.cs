using DbScriptManager.Api.Services;
using DbScriptManager.Domain.Constants;
using DbScriptManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DbScriptManager.Api.Registrations;

/// <summary>
/// Two ways in: a JWT from Auth/Login (browser) or a personal API key in X-Api-Key (MCP clients, scripts).
/// A policy scheme picks one per request; both produce the same user claims.
/// </summary>
public class JwtAuthRegistration : IWebApplicationBuilderRegistration
{
    private const string JwtOrApiKeyScheme = "JwtOrApiKey";
    private static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(1);

    public void RegisterServices(WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<CurrentUserTokenValidator>();
        builder.Services.AddAuthentication(JwtOrApiKeyScheme)
            .AddPolicyScheme(JwtOrApiKeyScheme, "JWT or API key", options => options.ForwardDefaultSelector = context =>
                context.Request.Headers.ContainsKey(ApiKeyAuthenticationHandler.HeaderName)
                    ? ApiKeyAuthenticationHandler.SchemeName
                    : JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer()
            .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(
                ApiKeyAuthenticationHandler.SchemeName, configureOptions: null);
        builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtConfig>>((bearer, jwtConfig) => ConfigureBearer(bearer, jwtConfig.Value));

        builder.Services.AddAuthorization(ConfigurePolicies);
    }

    private static void ConfigureBearer(JwtBearerOptions bearer, JwtConfig jwt)
    {
        bearer.MapInboundClaims = false;
        bearer.Events = new JwtBearerEvents { OnTokenValidated = CurrentUserTokenValidator.OnTokenValidated };
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = jwt.CreateSecurityKey(),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            NameClaimType = GeneralConstants.ClaimTypes.UserName,
            RoleClaimType = GeneralConstants.ClaimTypes.Role,
            ClockSkew = ClockSkew
        };
    }

    /// <summary>
    /// [Authorize] (and any endpoint without an attribute) means: signed in with the user's own password.
    /// Only endpoints marked with the PasswordChangeAllowed policy accept a temporary-password token.
    /// </summary>
    private static void ConfigurePolicies(AuthorizationOptions options)
    {
        var signedInWithOwnPassword = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(context =>
                !context.User.HasClaim(c => c.Type == GeneralConstants.ClaimTypes.PasswordChangeRequired))
            .Build();

        options.DefaultPolicy = signedInWithOwnPassword;
        options.FallbackPolicy = signedInWithOwnPassword;
        options.AddPolicy(GeneralConstants.Policies.PasswordChangeAllowed, policy => policy.RequireAuthenticatedUser());
    }
}
