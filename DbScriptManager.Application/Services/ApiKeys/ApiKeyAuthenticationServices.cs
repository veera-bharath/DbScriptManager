using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Application.Services.ApiKeys;

public class ApiKeyAuthenticationServices(IUnitOfWork unitOfWork, TimeProvider timeProvider) : IApiKeyAuthenticationServices
{
    /// <summary>"Last used" is only written this often, so busy MCP sessions don't write on every call.</summary>
    private static readonly TimeSpan LastUsedInterval = TimeSpan.FromMinutes(5);

    public async Task<User?> FindActiveOwnerAsync(string? presentedKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(presentedKey) || !presentedKey.StartsWith(ApiKeyServices.KeyPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var now = timeProvider.UtcNow();
        var hash = SecretToken.Hash(presentedKey.Trim());
        var apiKey = await unitOfWork.GetRepository<ApiKey>().Table.FirstOrDefaultAsync(k => k.KeyHash == hash, ct);
        if (apiKey is null || !apiKey.IsUsable(now))
        {
            return null;
        }

        var owner = await unitOfWork.GetRepository<User>().TableNoTracking
            .FirstOrDefaultAsync(u => u.ID == apiKey.UserID && u.IsActive, ct);
        if (owner is not null && apiKey.RecordUse(now, LastUsedInterval))
        {
            await unitOfWork.SaveAsync(ct);
        }

        return owner;
    }
}
