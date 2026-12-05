using DbScriptManager.Domain.Entities;

namespace DbScriptManager.Application.Services.ApiKeys;

public interface IApiKeyAuthenticationServices
{
    /// <summary>
    /// The owner of a presented key, or null when the key is unknown, revoked, expired,
    /// or belongs to a user who is no longer active.
    /// </summary>
    Task<User?> FindActiveOwnerAsync(string? presentedKey, CancellationToken ct);
}
