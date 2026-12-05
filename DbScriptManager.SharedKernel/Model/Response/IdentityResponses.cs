using DbScriptManager.SharedKernel.Shared;

namespace DbScriptManager.SharedKernel.Model.Response;

public class UserProfileResponse
{
    public Guid Id { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public UserRole Role { get; init; }
    public bool MustChangePassword { get; init; }
}

/// <summary>Returned after sign-in. The refresh token travels in an HttpOnly cookie, never in this body.</summary>
public class AuthResponse
{
    public string AccessToken { get; init; } = string.Empty;
    public DateTime ExpiresAt { get; init; }
    public UserProfileResponse User { get; init; } = new();
}

public class UserResponse
{
    public Guid Id { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public UserRole Role { get; init; }
    public bool IsActive { get; init; }
    public bool MustChangePassword { get; init; }
    public DateTime? LockoutEndsAt { get; init; }

    /// <summary>Projects the user may see, by project name. Admins may do everything regardless.</summary>
    public List<ProjectPermissionResponse> ProjectPermissions { get; init; } = [];

    public AuditInfoResponse Audit { get; init; } = new();
}

public class ProjectPermissionResponse : ProjectAccessResponse
{
    public Guid ProjectId { get; init; }
    public string ProjectName { get; init; } = string.Empty;
}
