using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Domain.Entities;
using DbScriptManager.Domain.Exception;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Application.Services.Projects;

public class ProjectAccessServices(IUnitOfWork unitOfWork, ICurrentUserService currentUser) : IProjectAccessServices
{
    private bool HasAccessToEverything => currentUser.IsAdmin || currentUser.Source == ChangeSource.System;

    public IQueryable<Project> ReadableProjects()
    {
        var projects = unitOfWork.GetRepository<Project>().TableNoTracking;
        if (HasAccessToEverything)
        {
            return projects;
        }

        var readableIds = CurrentUserPermissions().Where(p => p.CanRead).Select(p => p.ProjectID);
        return projects.Where(p => readableIds.Contains(p.ID));
    }

    public async Task<ProjectAccessLookup> GetAccessLookupAsync(CancellationToken ct)
    {
        if (HasAccessToEverything)
        {
            return new ProjectAccessLookup(hasAccessToEverything: true, new Dictionary<Guid, ProjectAccess>());
        }

        var permissions = await CurrentUserPermissions().Where(p => p.CanRead).ToListAsync(ct);
        return new ProjectAccessLookup(hasAccessToEverything: false, permissions.ToDictionary(p => p.ProjectID, p => p.Access));
    }

    public async Task<ProjectAccess> EnsureAsync(Guid projectId, ProjectAccess required, CancellationToken ct)
    {
        var access = await GetAccessAsync(projectId, ct);
        if (!access.HasFlag(ProjectAccess.Read))
        {
            throw new DomainNotFoundException("Project", projectId);
        }

        if (!access.HasFlag(required))
        {
            throw new DomainForbiddenException(await ForbiddenMessageAsync(projectId, required, ct));
        }

        return access;
    }

    public async Task GrantFullAccessToCreatorAsync(Project project, CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId)
        {
            return;
        }

        var user = await unitOfWork.GetRepository<User>().Table.FirstOrDefaultAsync(u => u.ID == userId, ct);
        if (user is null)
        {
            return;
        }

        var permission = new ProjectPermission { UserID = user.ID, User = user, ProjectID = project.ID, Project = project };
        permission.SetAccess(ProjectAccess.Full);
        unitOfWork.GetRepository<ProjectPermission>().Add(permission);
    }

    private async Task<ProjectAccess> GetAccessAsync(Guid projectId, CancellationToken ct)
    {
        if (HasAccessToEverything)
        {
            return ProjectAccess.Full;
        }

        var permission = await CurrentUserPermissions().FirstOrDefaultAsync(p => p.ProjectID == projectId, ct);
        return permission?.Access ?? ProjectAccess.None;
    }

    private IQueryable<ProjectPermission> CurrentUserPermissions()
    {
        var userId = currentUser.UserId ?? Guid.Empty;
        return unitOfWork.GetRepository<ProjectPermission>().TableNoTracking.Where(p => p.UserID == userId);
    }

    private async Task<string> ForbiddenMessageAsync(Guid projectId, ProjectAccess required, CancellationToken ct)
    {
        var projectName = await unitOfWork.GetRepository<Project>().TableNoTracking
            .Where(p => p.ID == projectId)
            .Select(p => p.Name)
            .FirstOrDefaultAsync(ct);
        return $"You don't have permission to {ActionOf(required)} project '{projectName}'. Ask an Admin for access.";
    }

    private static string ActionOf(ProjectAccess required) => required switch
    {
        ProjectAccess.Create => "add items to",
        ProjectAccess.Update => "change items in",
        ProjectAccess.Delete => "delete items in",
        _ => "open"
    };
}
