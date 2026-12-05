using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Application.Profiles;
using DbScriptManager.Domain.Constants;
using DbScriptManager.Domain.Entities;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Application.Services.Authentication;

public class AuthServices(
    IUnitOfWork unitOfWork,
    IPasswordHashingServices passwordHashing,
    IAccessTokenServices accessTokens,
    IRefreshTokenServices refreshTokens,
    TimeProvider timeProvider) : IAuthServices
{
    // Verified against when the user does not exist, so response time doesn't reveal valid user names.
    private readonly Lazy<string> _dummyHash = new(() => passwordHashing.Hash(Guid.NewGuid().ToString()));

    public async Task<AuthSession> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var now = timeProvider.UtcNow();
        var userName = TextInput.Clean(request.UserName);
        var user = await unitOfWork.GetRepository<User>().Table.FirstOrDefaultAsync(u => u.UserName == userName, ct);

        if (user is null)
        {
            passwordHashing.Verify(_dummyHash.Value, request.Password);
            throw new DomainUnauthorizedException(GeneralConstants.InvalidCredentials);
        }

        if (user.IsLockedOut(now))
        {
            throw new DomainUnauthorizedException(GeneralConstants.AccountLocked);
        }

        if (!user.IsActive || !passwordHashing.Verify(user.PasswordHash, request.Password))
        {
            user.RecordFailedLogin(now);
            await unitOfWork.SaveAsync(ct);
            throw new DomainUnauthorizedException(GeneralConstants.InvalidCredentials);
        }

        user.RecordSuccessfulLogin();
        return await StartSessionAsync(user, now, replacing: null, ct);
    }

    public async Task<AuthSession> RefreshAsync(string? refreshToken, CancellationToken ct)
    {
        var now = timeProvider.UtcNow();
        var stored = await FindRefreshTokenAsync(refreshToken, ct)
            ?? throw new DomainUnauthorizedException(GeneralConstants.SessionExpired);

        if (stored.WasRotated)
        {
            await unitOfWork.RevokeAllRefreshTokensAsync(stored.UserID, now, ct);
            await unitOfWork.SaveAsync(ct);
            throw new DomainUnauthorizedException(GeneralConstants.SessionExpired);
        }

        if (!stored.IsActive(now))
        {
            throw new DomainUnauthorizedException(GeneralConstants.SessionExpired);
        }

        var user = await GetActiveUserAsync(stored.UserID, ct);
        return await StartSessionAsync(user, now, replacing: stored, ct);
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken ct)
    {
        var stored = await FindRefreshTokenAsync(refreshToken, ct);
        if (stored is null)
        {
            return;
        }

        stored.Revoke(timeProvider.UtcNow());
        await unitOfWork.SaveAsync(ct);
    }

    public async Task<AuthSession> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var user = await GetActiveUserAsync(userId, ct);

        if (!passwordHashing.Verify(user.PasswordHash, request.CurrentPassword))
        {
            throw DomainBadRequestsException.ForField("CurrentPassword", "Current password is incorrect.");
        }

        var now = timeProvider.UtcNow();
        user.SetPassword(passwordHashing.Hash(request.NewPassword), mustChangeOnNextLogin: false);
        await unitOfWork.RevokeAllRefreshTokensAsync(user.ID, now, ct);
        return await StartSessionAsync(user, now, replacing: null, ct);
    }

    public async Task<UserProfileResponse> GetProfileAsync(Guid userId, CancellationToken ct) =>
        (await GetActiveUserAsync(userId, ct)).ToProfile();

    private async Task<AuthSession> StartSessionAsync(User user, DateTime now, RefreshToken? replacing, CancellationToken ct)
    {
        var refresh = refreshTokens.Issue(user.ID, now);
        unitOfWork.GetRepository<RefreshToken>().Add(refresh.Entity);
        replacing?.ReplaceWith(refresh.Entity, now);
        await unitOfWork.SaveAsync(ct);

        var access = accessTokens.Issue(user);
        var response = new AuthResponse { AccessToken = access.Token, ExpiresAt = access.ExpiresAt, User = user.ToProfile() };
        return new AuthSession(response, refresh.Value, refresh.Entity.ExpiresAt);
    }

    private async Task<RefreshToken?> FindRefreshTokenAsync(string? value, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var hash = refreshTokens.Hash(value);
        return await unitOfWork.GetRepository<RefreshToken>().Table.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
    }

    private async Task<User> GetActiveUserAsync(Guid userId, CancellationToken ct) =>
        await unitOfWork.GetRepository<User>().Table.FirstOrDefaultAsync(u => u.ID == userId && u.IsActive, ct)
        ?? throw new DomainUnauthorizedException(GeneralConstants.SessionExpired);
}
