namespace DbScriptManager.SharedKernel.Model.Response;

public class ApiKeyResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;

    /// <summary>First characters of the key, to tell keys apart.</summary>
    public string Prefix { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public DateTime? LastUsedAt { get; init; }
    public DateTime? RevokedAt { get; init; }
}

/// <summary>A new key. <see cref="Key"/> is shown only in this response and can't be retrieved later.</summary>
public class CreatedApiKeyResponse
{
    public ApiKeyResponse ApiKey { get; init; } = new();
    public string Key { get; init; } = string.Empty;
}
