using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Application.Profiles;
using DbScriptManager.Application.Services.Common;
using DbScriptManager.Application.Services.Projects;
using DbScriptManager.Domain.Entities;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Application.Services.Releases;

public class ReleaseServices(
    IUnitOfWork unitOfWork,
    IContentDeletionServices deletion,
    ICurrentUserService currentUser,
    TimeProvider timeProvider,
    IProjectAccessServices projectAccess) : IReleaseServices
{
    public async Task<List<ReleaseSummaryResponse>> GetReleasesByProjectAsync(IdRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        await unitOfWork.EnsureExistsAsync<Project>(request.Id, "Project", ct);
        await projectAccess.EnsureAsync(request.Id, ProjectAccess.Read, ct);

        return await unitOfWork.GetRepository<Release>().TableNoTracking
            .Where(r => r.ProjectID == request.Id)
            .OrderByDescending(r => r.Created)
            .Select(r => new ReleaseSummaryResponse
            {
                Id = r.ID,
                Name = r.Name,
                Description = r.Description,
                Status = r.Status,
                DatabaseCount = r.Databases.Count,
                CompletedAt = r.CompletedAt,
                CompletedBy = r.CompletedBy,
                Modified = r.Modified
            })
            .ToListAsync(ct);
    }

    public async Task<ReleaseResponse> GetReleaseByIdAsync(IdRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var release = await unitOfWork.GetReleaseAsync(request.Id, ct);
        var access = await projectAccess.EnsureAsync(release.ProjectID, ProjectAccess.Read, ct);
        return release.ToResponse(access);
    }

    public async Task<ReleaseResponse> CreateReleaseAsync(CreateReleaseRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var project = await unitOfWork.GetProjectAsync(request.ProjectId, ct);
        var access = await projectAccess.EnsureAsync(project.ID, ProjectAccess.Create, ct);
        var name = TextInput.Clean(request.Name);
        await EnsureNameIsFreeAsync(project.ID, name, excludeId: null, ct);

        var release = new Release { ProjectID = project.ID, Project = project, Name = name, Description = TextInput.Clean(request.Description) };
        unitOfWork.GetRepository<Release>().Add(release);
        await unitOfWork.SaveAsync(ct);

        return release.ToResponse(access);
    }

    public async Task<ReleaseResponse> UpdateReleaseAsync(UpdateReleaseRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var release = await unitOfWork.GetReleaseAsync(request.Id, ct);
        var access = await projectAccess.EnsureAsync(release.ProjectID, ProjectAccess.Update, ct);
        release.EnsureEditable();
        unitOfWork.ExpectVersion(release, VersionToken.Decode(request.Version));
        var name = TextInput.Clean(request.Name);
        await EnsureNameIsFreeAsync(release.ProjectID, name, excludeId: release.ID, ct);

        release.Name = name;
        release.Description = TextInput.Clean(request.Description);
        await unitOfWork.SaveAsync(ct);

        return release.ToResponse(access);
    }

    public async Task DeleteReleaseAsync(IdRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var release = await unitOfWork.GetReleaseAsync(request.Id, ct);
        await projectAccess.EnsureAsync(release.ProjectID, ProjectAccess.Delete, ct);
        await deletion.DeleteReleaseAsync(release, ct);
        await unitOfWork.SaveAsync(ct);
    }

    /// <summary>Needs the ReleaseManager role (checked by the caller) and Update in the project.</summary>
    public async Task<ReleaseResponse> CompleteReleaseAsync(IdRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var release = await unitOfWork.GetReleaseAsync(request.Id, ct);
        var access = await projectAccess.EnsureAsync(release.ProjectID, ProjectAccess.Update, ct);
        release.Complete(currentUser.UserName, timeProvider.UtcNow());
        await unitOfWork.SaveAsync(ct);

        return release.ToResponse(access);
    }

    /// <summary>Needs the ReleaseManager role (checked by the caller) and Update in the project.</summary>
    public async Task<ReleaseResponse> ReopenReleaseAsync(IdRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var release = await unitOfWork.GetReleaseAsync(request.Id, ct);
        var access = await projectAccess.EnsureAsync(release.ProjectID, ProjectAccess.Update, ct);
        release.Reopen();
        await unitOfWork.SaveAsync(ct);

        return release.ToResponse(access);
    }

    private async Task EnsureNameIsFreeAsync(Guid projectId, string name, Guid? excludeId, CancellationToken ct)
    {
        var taken = await unitOfWork.GetRepository<Release>().TableNoTracking
            .AnyAsync(r => r.ProjectID == projectId && r.Name == name && r.ID != excludeId, ct);
        if (taken)
        {
            throw new DomainConflictException($"This project already has a release named '{name}'.");
        }
    }
}
