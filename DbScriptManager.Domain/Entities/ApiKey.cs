using DbScriptManager.Domain.Common;

namespace DbScriptManager.Domain.Entities;

/// <summary>
/// Personal key that lets a tool (e.g. an MCP client such as Claude Code) act as its owner.
/// Only a hash is stored; the full key is shown once when created.
/// </summary>
public class ApiKey : BaseEntity
{
    public const int NameMaxLength = FieldLimits.ApiKeyName;
    public const int PrefixLength = 12;

    public Guid UserID { get; init; }
    public User User { get; init; } = null!;

    /// <summary>What the key is for, e.g. "Claude Code – laptop".</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>First characters of the key, shown in lists so people can tell keys apart.</summary>
    public string Prefix { get; init; } = string.Empty;

    public string KeyHash { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public DateTime? LastUsedAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    public bool IsUsable(DateTime now) => RevokedAt is null && (ExpiresAt is null || ExpiresAt > now);

    public void Revoke(DateTime now) => RevokedAt ??= now;

    /// <summary>Records use at most once per <paramref name="interval"/>, to avoid a database write on every call.</summary>
    public bool RecordUse(DateTime now, TimeSpan interval)
    {
        if (LastUsedAt is not null && now - LastUsedAt < interval)
        {
            return false;
        }

        LastUsedAt = now;
        return true;
    }
}
