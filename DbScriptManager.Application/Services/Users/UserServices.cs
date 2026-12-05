using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Application.Profiles;
using DbScriptManager.Application.Services.Authentication;
using DbScriptManager.Domain.Entities;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Application.Services.Users;

public class UserServices(IUnitOfWork unitOfWork, IPasswordHashingServices passwordHashing, TimeProvider timeProvider)
    : IUserServices
{
    public async Task<List<UserResponse>> GetAllUsersAsync(CancellationToken ct)
    {
        var users = await unitOfWork.GetRepository<User>().TableNoTracking.OrderBy(u => u.UserName).ToListAsync(ct);
        var permissions = await GrantedPermissions().ToListAsync(ct);
        var permissionsByUser = permissions.ToLookup(p => p.UserID);

        return users.Select(u => u.ToResponse(ToResponses(permissionsByUser[u.ID]))).ToList();
    }

    public async Task<UserResponse> CreateUserAsync(CreateUserRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var userName = TextInput.Clean(request.UserName);
        if (await unitOfWork.GetRepository<User>().TableNoTracking.AnyAsync(u => u.UserName == userName, ct))
        {
            throw new DomainConflictException($"User name '{userName}' is already taken.");
        }

        var user = new User { UserName = userName, DisplayName = TextInput.Clean(request.DisplayName) };
        user.ChangeRole(request.Role);
        user.SetPassword(passwordHashing.Hash(request.TemporaryPassword), mustChangeOnNextLogin: true);
        unitOfWork.GetRepository<User>().Add(user);
        var permissions = await SetProjectPermissionsAsync(user, request.ProjectPermissions ?? [], ct);
        await unitOfWork.SaveAsync(ct);

        return user.ToResponse(permissions);
    }

    public async Task<UserResponse> UpdateUserAsync(UpdateUserRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var user = await GetUserAsync(request.Id, ct);
        unitOfWork.ExpectVersion(user, VersionToken.Decode(request.Version));
        await EnsureAnotherAdminRemainsAsync(user, request, ct);

        user.DisplayName = TextInput.Clean(request.DisplayName);
        user.ChangeRole(request.Role);
        user.SetActive(request.IsActive);
        if (!user.IsActive)
        {
            await unitOfWork.RevokeAllRefreshTokensAsync(user.ID, timeProvider.UtcNow(), ct);
        }

        var permissions = request.ProjectPermissions is null
            ? ToResponses(await GrantedPermissions().Where(p => p.UserID == user.ID).ToListAsync(ct))
            : await SetProjectPermissionsAsync(user, request.ProjectPermissions, ct);
        await unitOfWork.SaveAsync(ct);

        return user.ToResponse(permissions);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var user = await GetUserAsync(request.Id, ct);

        user.SetPassword(passwordHashing.Hash(request.TemporaryPassword), mustChangeOnNextLogin: true);
        user.ClearLockout();
        await unitOfWork.RevokeAllRefreshTokensAsync(user.ID, timeProvider.UtcNow(), ct);
        await unitOfWork.SaveAsync(ct);
    }

    /// <summary>
    /// Makes the user's permissions match <paramref name="requested"/>: listed projects get exactly the rights given,
    /// projects left out lose all rights. Returns the projects the user can now see.
    /// </summary>
    private async Task<List<ProjectPermissionResponse>> SetProjectPermissionsAsync(
        User user, List<ProjectPermissionRequest> requested, CancellationToken ct)
    {
        var accessByProject = ToAccessByProject(requested);
        var projects = await LoadProjectsAsync(accessByProject.Keys, ct);
        var existing = await unitOfWork.GetRepository<ProjectPermission>().Table
            .Where(p => p.UserID == user.ID)
            .ToListAsync(ct);

        foreach (var permission in existing)
        {
            permission.SetAccess(accessByProject.GetValueOrDefault(permission.ProjectID));
        }

        foreach (var (projectId, access) in accessByProject.Where(a => existing.All(p => p.ProjectID != a.Key)))
        {
            var permission = new ProjectPermission { UserID = user.ID, User = user, ProjectID = projectId, Project = projects[projectId] };
            permission.SetAccess(access);
            unitOfWork.GetRepository<ProjectPermission>().Add(permission);
        }

        return accessByProject
            .Where(a => a.Value.HasFlag(ProjectAccess.Read))
            .Select(a => projects[a.Key].ToPermissionResponse(a.Value))
            .OrderBy(p => p.ProjectName)
            .ToList();
    }

    private static Dictionary<Guid, ProjectAccess> ToAccessByProject(List<ProjectPermissionRequest> requested)
    {
        if (requested.Select(p => p.ProjectId).Distinct().Count() != requested.Count)
        {
            throw DomainBadRequestsException.ForField("ProjectPermissions", "Each project may be listed only once.");
        }

        return requested.ToDictionary(p => p.ProjectId, p => ProjectPermission.WithImpliedRead(p.ToAccess()));
    }

    private async Task<Dictionary<Guid, Project>> LoadProjectsAsync(IReadOnlyCollection<Guid> projectIds, CancellationToken ct)
    {
        var projects = await unitOfWork.GetRepository<Project>().Table
            .Where(p => projectIds.Contains(p.ID))
            .ToDictionaryAsync(p => p.ID, ct);
        if (projects.Count != projectIds.Count)
        {
            throw DomainBadRequestsException.ForField("ProjectPermissions", "One or more projects don't exist.");
        }

        return projects;
    }

    /// <summary>Permissions that grant access to a project that still exists, with the project loaded.</summary>
    private IQueryable<ProjectPermission> GrantedPermissions() =>
        unitOfWork.GetRepository<ProjectPermission>().TableNoTracking
            .Include(p => p.Project)
            .Where(p => p.CanRead && p.Project != null);

    private static List<ProjectPermissionResponse> ToResponses(IEnumerable<ProjectPermission> permissions) =>
        permissions.Select(p => p.Project!.ToPermissionResponse(p.Access)).OrderBy(p => p.ProjectName).ToList();

    private async Task<User> GetUserAsync(Guid id, CancellationToken ct) =>
        await unitOfWork.GetRepository<User>().Table.FirstOrDefaultAsync(u => u.ID == id, ct)
        ?? throw new DomainNotFoundException("User", id);

    /// <summary>Prevents locking everyone out of user administration.</summary>
    private async Task EnsureAnotherAdminRemainsAsync(User user, UpdateUserRequest request, CancellationToken ct)
    {
        var isActiveAdmin = user.IsActive && user.Role == UserRole.Admin;
        var staysActiveAdmin = request.IsActive && request.Role == UserRole.Admin;
        if (!isActiveAdmin || staysActiveAdmin)
        {
            return;
        }

        var otherAdminExists = await unitOfWork.GetRepository<User>().TableNoTracking
            .AnyAsync(u => u.ID != user.ID && u.IsActive && u.Role == UserRole.Admin, ct);
        if (!otherAdminExists)
        {
            throw new DomainConflictException("At least one active Admin must remain.");
        }
    }
}
