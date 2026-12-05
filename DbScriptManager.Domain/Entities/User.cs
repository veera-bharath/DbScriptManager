using DbScriptManager.Domain.Common;

namespace DbScriptManager.Domain.Entities;

public class User : AuditableWithBaseEntity, INamedEntity
{
    public const int UserNameMaxLength = FieldLimits.UserName;
    public const int DisplayNameMaxLength = FieldLimits.DisplayName;
    public const int MaxFailedLogins = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public string UserName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    string INamedEntity.Name => UserName;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; } = UserRole.User;
    public bool IsActive { get; private set; } = true;
    public bool MustChangePassword { get; private set; }

    /// <summary>
    /// Changes whenever the password, role or active state changes. Access tokens carry the stamp
    /// they were issued with; a token with an old stamp is rejected on the next request.
    /// </summary>
    public Guid SecurityStamp { get; private set; } = Guid.NewGuid();

    public int FailedLoginCount { get; private set; }
    public DateTime? LockoutEndsAt { get; private set; }

    public bool IsLockedOut(DateTime now) => LockoutEndsAt > now;

    public void SetPassword(string passwordHash, bool mustChangeOnNextLogin)
    {
        PasswordHash = passwordHash;
        MustChangePassword = mustChangeOnNextLogin;
        RotateSecurityStamp();
    }

    public void ChangeRole(UserRole role)
    {
        if (Role == role)
        {
            return;
        }

        Role = role;
        RotateSecurityStamp();
    }

    public void SetActive(bool isActive)
    {
        if (IsActive == isActive)
        {
            return;
        }

        IsActive = isActive;
        RotateSecurityStamp();
    }

    public void RecordFailedLogin(DateTime now)
    {
        FailedLoginCount++;
        if (FailedLoginCount >= MaxFailedLogins)
        {
            LockoutEndsAt = now.Add(LockoutDuration);
            FailedLoginCount = 0;
        }
    }

    public void RecordSuccessfulLogin() => ClearLockout();

    public void ClearLockout()
    {
        FailedLoginCount = 0;
        LockoutEndsAt = null;
    }

    private void RotateSecurityStamp() => SecurityStamp = Guid.NewGuid();
}
