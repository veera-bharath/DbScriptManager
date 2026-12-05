using System.Security.Claims;
using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Application.Configuration;
using DbScriptManager.Domain.Constants;
using DbScriptManager.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DbScriptManager.Infrastructure.Identity;

internal sealed class JwtTokenServices(
    IOptions<JwtConfig> jwtConfig,
    IOptions<AuthTokenConfig> tokenConfig,
    TimeProvider timeProvider) : IAccessTokenServices
{
    private readonly JsonWebTokenHandler _handler = new();

    public AccessToken Issue(User user)
    {
        var jwt = jwtConfig.Value;
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expiresAt = now.AddMinutes(tokenConfig.Value.AccessTokenMinutes);

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            Subject = new ClaimsIdentity(CreateClaims(user)),
            SigningCredentials = new SigningCredentials(jwt.CreateSecurityKey(), SecurityAlgorithms.HmacSha256)
        });

        return new AccessToken(token, expiresAt);
    }

    private static IEnumerable<Claim> CreateClaims(User user) =>
        UserClaims.For(user).Append(new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()));
}
