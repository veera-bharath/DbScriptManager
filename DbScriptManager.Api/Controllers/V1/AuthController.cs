using System.Security.Claims;
using Asp.Versioning;
using DbScriptManager.Api.Class;
using DbScriptManager.Api.Registrations;
using DbScriptManager.Application.Services.Authentication;
using DbScriptManager.Domain.Constants;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DbScriptManager.Api.Controllers.V1;

/// <summary>Sign-in, session refresh, sign-out and password change.</summary>
[Route("v{version:apiVersion}/[controller]")]
[ApiController]
[ApiVersion("1.0")]
public class AuthController(IAuthServices authServices) : ControllerBase
{
    /// <summary>Signs in. Returns an access token; the refresh token is set as an HttpOnly cookie.</summary>
    [HttpPost("[action]")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingRegistration.LoginPolicy)]
    [ProducesResponseType<ResponseModel<AuthResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct) =>
        Ok(StartSession(await authServices.LoginAsync(request, ct)));

    /// <summary>Exchanges the refresh-token cookie for a new access token and rotates the cookie.</summary>
    [HttpPost("[action]")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingRegistration.LoginPolicy)]
    [ProducesResponseType<ResponseModel<AuthResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Refresh(CancellationToken ct) =>
        Ok(StartSession(await authServices.RefreshAsync(RefreshTokenCookie.Read(Request), ct)));

    /// <summary>Ends the current session and clears the cookie.</summary>
    [HttpPost("[action]")]
    [AllowAnonymous]
    [ProducesResponseType<ResponseModel<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await authServices.LogoutAsync(RefreshTokenCookie.Read(Request), ct);
        RefreshTokenCookie.Delete(Response);
        return Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, true));
    }

    /// <summary>Changes the password (also with a temporary password) and starts a fresh session.</summary>
    [HttpPost("[action]")]
    [Authorize(Policy = GeneralConstants.Policies.PasswordChangeAllowed)]
    [ProducesResponseType<ResponseModel<AuthResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct) =>
        Ok(StartSession(await authServices.ChangePasswordAsync(CurrentUserId, request, ct)));

    /// <summary>The signed-in user's profile.</summary>
    [HttpPost("[action]")]
    [Authorize(Policy = GeneralConstants.Policies.PasswordChangeAllowed)]
    [ProducesResponseType<ResponseModel<UserProfileResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProfile(CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await authServices.GetProfileAsync(CurrentUserId, ct)));

    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(GeneralConstants.ClaimTypes.UserId), out var id)
            ? id
            : throw new DomainUnauthorizedException(GeneralConstants.SessionExpired);

    private ResponseModel<AuthResponse> StartSession(AuthSession session)
    {
        RefreshTokenCookie.Write(Response, session.RefreshToken, session.RefreshTokenExpiresAt);
        return ResponseModel.SuccessResponse(GeneralConstants.Success, session.Response);
    }
}
