using System.Security.Claims;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Domain.Constants;
using DbScriptManager.Domain.Entities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Api.Services;

/// <summary>
/// Runs on every request after the JWT signature and lifetime check. Rejects the token when the user
/// was deactivated or their password, role or active state changed since it was issued, so such
/// changes take effect immediately instead of when the token expires.
/// </summary>
public sealed class CurrentUserTokenValidator(IUnitOfWork unitOfWork)
{
    private const string StaleTokenMessage = "Token no longer matches the user's account.";

    public static Task OnTokenValidated(TokenValidatedContext context) =>
        context.HttpContext.RequestServices.GetRequiredService<CurrentUserTokenValidator>().ValidateAsync(context);

    private async Task ValidateAsync(TokenValidatedContext context)
    {
        var principal = context.Principal;
        var hasUserId = Guid.TryParse(principal?.FindFirstValue(GeneralConstants.ClaimTypes.UserId), out var userId);
        var hasStamp = Guid.TryParse(principal?.FindFirstValue(GeneralConstants.ClaimTypes.SecurityStamp), out var tokenStamp);
        if (!hasUserId || !hasStamp)
        {
            context.Fail(StaleTokenMessage);
            return;
        }

        var isCurrent = await unitOfWork.GetRepository<User>().TableNoTracking.AnyAsync(
            u => u.ID == userId && u.IsActive && u.SecurityStamp == tokenStamp,
            context.HttpContext.RequestAborted);
        if (!isCurrent)
        {
            context.Fail(StaleTokenMessage);
        }
    }
}
