using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Application.Services.Authentication;

internal static class RefreshTokenRevocation
{
    /// <summary>Signs the user out everywhere by revoking all their active refresh tokens. Callers save.</summary>
    public static async Task RevokeAllRefreshTokensAsync(
        this IUnitOfWork unitOfWork, Guid userId, DateTime now, CancellationToken ct)
    {
        var activeTokens = await unitOfWork.GetRepository<RefreshToken>().Table
            .Where(t => t.UserID == userId && t.RevokedAt == null)
            .ToListAsync(ct);

        foreach (var token in activeTokens)
        {
            token.Revoke(now);
        }
    }
}
