using System.ComponentModel.DataAnnotations;
using DbScriptManager.SharedKernel.Attributes;
using DbScriptManager.SharedKernel.Shared;

namespace DbScriptManager.SharedKernel.Model.Request;

public class LoginRequest
{
    [Required]
    public string UserName { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;
}

public class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; init; } = string.Empty;

    [Required]
    [StringLength(FieldLimits.PasswordMax, MinimumLength = FieldLimits.PasswordMin)]
    public string NewPassword { get; init; } = string.Empty;
}

public class CreateUserRequest
{
    [RequiredText(FieldLimits.UserName)]
    [RegularExpression(@"^\s*[A-Za-z0-9._\-@]+\s*$", ErrorMessage = "UserName may only contain letters, digits and . _ - @")]
    public string UserName { get; init; } = string.Empty;

    [RequiredText(FieldLimits.DisplayName)]
    public string DisplayName { get; init; } = string.Empty;

    [EnumDataType(typeof(UserRole))]
    public UserRole Role { get; init; }

    /// <summary>The user must replace this at first sign-in.</summary>
    [Required]
    [StringLength(FieldLimits.PasswordMax, MinimumLength = FieldLimits.PasswordMin)]
    public string TemporaryPassword { get; init; } = string.Empty;

    /// <summary>The projects the user may work in. Omitted: none (until they create a project themselves).</summary>
    public List<ProjectPermissionRequest>? ProjectPermissions { get; init; }
}

/// <summary>A user's rights in one project. Create, Update or Delete without Read gets Read added.</summary>
public class ProjectPermissionRequest
{
    [NotEmptyGuid]
    public Guid ProjectId { get; init; }

    public bool CanCreate { get; init; }
    public bool CanRead { get; init; }
    public bool CanUpdate { get; init; }
    public bool CanDelete { get; init; }
}

public class UpdateUserRequest
{
    [NotEmptyGuid]
    public Guid Id { get; init; }

    [RequiredText(FieldLimits.DisplayName)]
    public string DisplayName { get; init; } = string.Empty;

    [EnumDataType(typeof(UserRole))]
    public UserRole Role { get; init; }

    public bool IsActive { get; init; }

    [Required]
    public string Version { get; init; } = string.Empty;

    /// <summary>
    /// The complete list of projects the user may work in; projects left out lose all access.
    /// Omitted (null): the user's project permissions stay as they are.
    /// </summary>
    public List<ProjectPermissionRequest>? ProjectPermissions { get; init; }
}

public class ResetPasswordRequest
{
    [NotEmptyGuid]
    public Guid Id { get; init; }

    [Required]
    [StringLength(FieldLimits.PasswordMax, MinimumLength = FieldLimits.PasswordMin)]
    public string TemporaryPassword { get; init; } = string.Empty;
}
