using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Application.Services.Authentication;

/// <summary>
/// A successful sign-in. The API returns <see cref="Response"/> in the body and puts the
/// refresh token in an HttpOnly cookie.
/// </summary>
public sealed record AuthSession(AuthResponse Response, string RefreshToken, DateTime RefreshTokenExpiresAt);

public interface IAuthServices
{
    Task<AuthSession> LoginAsync(LoginRequest request, CancellationToken ct);

    /// <summary>
    /// Exchanges a refresh token for a new session and rotates it.
    /// Presenting an already-rotated token revokes every session of that user.
    /// </summary>
    Task<AuthSession> RefreshAsync(string? refreshToken, CancellationToken ct);

    Task LogoutAsync(string? refreshToken, CancellationToken ct);

    /// <summary>Changes the password, ends all other sessions, and returns a fresh session.</summary>
    Task<AuthSession> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct);

    Task<UserProfileResponse> GetProfileAsync(Guid userId, CancellationToken ct);
}
