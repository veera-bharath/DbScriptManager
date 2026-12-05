using System.Security.Claims;
using System.Text.Encodings.Web;
using DbScriptManager.Application.Services.ApiKeys;
using DbScriptManager.Domain.Constants;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DbScriptManager.Infrastructure.Identity;

/// <summary>
/// Signs a request in as the owner of the personal API key in the <c>X-Api-Key</c> header.
/// The owner is looked up on every request, so revoking the key or deactivating the user takes effect at once.
/// </summary>
public sealed class ApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IApiKeyAuthenticationServices apiKeys) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "ApiKey";
    public const string HeaderName = "X-Api-Key";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderName, out var presentedKey))
        {
            return AuthenticateResult.NoResult();
        }

        var owner = await apiKeys.FindActiveOwnerAsync(presentedKey.ToString(), Context.RequestAborted);
        if (owner is null)
        {
            return AuthenticateResult.Fail("Invalid, revoked or expired API key.");
        }

        var identity = new ClaimsIdentity(
            UserClaims.For(owner),
            SchemeName,
            GeneralConstants.ClaimTypes.UserName,
            GeneralConstants.ClaimTypes.Role);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }
}
