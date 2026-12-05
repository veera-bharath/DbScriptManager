using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Application.Services.Users;

/// <summary>User administration. Callers must check the current user is an Admin.</summary>
public interface IUserServices
{
    Task<List<UserResponse>> GetAllUsersAsync(CancellationToken ct);

    Task<UserResponse> CreateUserAsync(CreateUserRequest request, CancellationToken ct);

    /// <summary>Deactivating a user also signs them out everywhere. The last active Admin can't be removed.</summary>
    Task<UserResponse> UpdateUserAsync(UpdateUserRequest request, CancellationToken ct);

    /// <summary>Sets a temporary password, unlocks the account and signs the user out everywhere.</summary>
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct);
}
