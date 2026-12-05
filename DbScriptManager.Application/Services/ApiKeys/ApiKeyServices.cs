using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Domain.Entities;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Application.Services.ApiKeys;

public class ApiKeyServices(IUnitOfWork unitOfWork, TimeProvider timeProvider) : IApiKeyServices
{
    /// <summary>Recognisable start of every key, so leaked keys are easy to spot (e.g. by secret scanners).</summary>
    public const string KeyPrefix = "dsm_";

    public async Task<List<ApiKeyResponse>> GetMyApiKeysAsync(Guid userId, CancellationToken ct)
    {
        var keys = await unitOfWork.GetRepository<ApiKey>().TableNoTracking
            .Where(k => k.UserID == userId)
            .OrderByDescending(k => k.CreatedAt)
            .ToListAsync(ct);
        return keys.Select(ToResponse).ToList();
    }

    public async Task<CreatedApiKeyResponse> CreateApiKeyAsync(Guid userId, CreateApiKeyRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var now = timeProvider.UtcNow();
        var key = SecretToken.Create(KeyPrefix);

        var apiKey = new ApiKey
        {
            UserID = userId,
            Name = TextInput.Clean(request.Name),
            Prefix = key[..ApiKey.PrefixLength],
            KeyHash = SecretToken.Hash(key),
            CreatedAt = now,
            ExpiresAt = request.ExpiresInDays is { } days ? now.AddDays(days) : null
        };
        unitOfWork.GetRepository<ApiKey>().Add(apiKey);
        await unitOfWork.SaveAsync(ct);

        return new CreatedApiKeyResponse { ApiKey = ToResponse(apiKey), Key = key };
    }

    public async Task RevokeApiKeyAsync(Guid userId, IdRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var apiKey = await unitOfWork.GetRepository<ApiKey>().Table
            .FirstOrDefaultAsync(k => k.ID == request.Id && k.UserID == userId, ct)
            ?? throw new DomainNotFoundException("API key", request.Id);

        apiKey.Revoke(timeProvider.UtcNow());
        await unitOfWork.SaveAsync(ct);
    }

    private static ApiKeyResponse ToResponse(ApiKey key) => new()
    {
        Id = key.ID,
        Name = key.Name,
        Prefix = key.Prefix,
        CreatedAt = key.CreatedAt,
        ExpiresAt = key.ExpiresAt,
        LastUsedAt = key.LastUsedAt,
        RevokedAt = key.RevokedAt
    };
}
