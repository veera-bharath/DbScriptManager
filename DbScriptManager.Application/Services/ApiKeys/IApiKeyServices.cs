using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Application.Services.ApiKeys;

/// <summary>A user's own API keys. Every method only touches keys of <c>userId</c>.</summary>
public interface IApiKeyServices
{
    Task<List<ApiKeyResponse>> GetMyApiKeysAsync(Guid userId, CancellationToken ct);

    /// <summary>The returned key is shown once; only its hash is stored.</summary>
    Task<CreatedApiKeyResponse> CreateApiKeyAsync(Guid userId, CreateApiKeyRequest request, CancellationToken ct);

    Task RevokeApiKeyAsync(Guid userId, IdRequest request, CancellationToken ct);
}
