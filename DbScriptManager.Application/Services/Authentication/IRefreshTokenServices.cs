using DbScriptManager.Domain.Entities;

namespace DbScriptManager.Application.Services.Authentication;

/// <summary>A refresh token entity plus the plain value, which is only ever sent to the client.</summary>
public sealed record IssuedRefreshToken(RefreshToken Entity, string Value);

public interface IRefreshTokenServices
{
    IssuedRefreshToken Issue(Guid userId, DateTime now);

    /// <summary>The stored form of a refresh token value (SHA-256, hex).</summary>
    string Hash(string value);
}
