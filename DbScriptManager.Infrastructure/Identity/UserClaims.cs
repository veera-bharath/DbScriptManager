using System.Security.Claims;
using DbScriptManager.Domain.Constants;
using DbScriptManager.Domain.Entities;

namespace DbScriptManager.Infrastructure.Identity;

/// <summary>The claims that identify a user, the same whether they signed in with a password (JWT) or an API key.</summary>
public static class UserClaims
{
    public static IEnumerable<Claim> For(User user)
    {
        yield return new Claim(GeneralConstants.ClaimTypes.UserId, user.ID.ToString());
        yield return new Claim(GeneralConstants.ClaimTypes.UserName, user.UserName);
        yield return new Claim(GeneralConstants.ClaimTypes.DisplayName, user.DisplayName);
        yield return new Claim(GeneralConstants.ClaimTypes.Role, user.Role.ToString());
        yield return new Claim(GeneralConstants.ClaimTypes.SecurityStamp, user.SecurityStamp.ToString());

        if (user.MustChangePassword)
        {
            yield return new Claim(GeneralConstants.ClaimTypes.PasswordChangeRequired, "true");
        }
    }
}
