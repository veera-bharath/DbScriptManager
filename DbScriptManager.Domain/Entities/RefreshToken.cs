using DbScriptManager.Domain.Common;

namespace DbScriptManager.Domain.Entities;

/// <summary>
/// Long-lived token that buys a new access token. Only its hash is stored.
/// Rotated on every use; <see cref="ReplacedByID"/> links the chain for reuse detection.
/// </summary>
public class RefreshToken : BaseEntity
{
    public Guid UserID { get; init; }
    public User User { get; init; } = null!;

    public string TokenHash { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime ExpiresAt { get; init; }

    public DateTime? RevokedAt { get; private set; }
    public Guid? ReplacedByID { get; private set; }

    public bool IsActive(DateTime now) => RevokedAt is null && ExpiresAt > now;

    /// <summary>True when this token was already exchanged; presenting it again suggests it was stolen.</summary>
    public bool WasRotated => ReplacedByID is not null;

    public void Revoke(DateTime now) => RevokedAt ??= now;

    public void ReplaceWith(RefreshToken successor, DateTime now)
    {
        Revoke(now);
        ReplacedByID = successor.ID;
    }
}
