using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Configuration;
using DbScriptManager.Domain.Constants;
using DbScriptManager.Domain.Entities;
using Microsoft.Extensions.Options;

namespace DbScriptManager.Application.Services.Authentication;

[DependencyInjectionType(GeneralConstants.DependencyInjectionTypes.Singleton)]
public class RefreshTokenServices(IOptions<AuthTokenConfig> config) : IRefreshTokenServices
{
    public IssuedRefreshToken Issue(Guid userId, DateTime now)
    {
        var value = SecretToken.Create();
        var entity = new RefreshToken
        {
            UserID = userId,
            TokenHash = Hash(value),
            CreatedAt = now,
            ExpiresAt = now.AddDays(config.Value.RefreshTokenDays)
        };

        return new IssuedRefreshToken(entity, value);
    }

    public string Hash(string value) => SecretToken.Hash(value);
}
