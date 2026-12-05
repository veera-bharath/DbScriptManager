using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Application.Profiles;
using DbScriptManager.Application.Services.Common;
using DbScriptManager.Domain.Entities;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Application.Services.Projects;

public class ProjectServices(IUnitOfWork unitOfWork, IContentDeletionServices deletion, IProjectAccessServices projectAccess)
    : IProjectServices
{
    /// <summary>The projects the current user may see.</summary>
    public async Task<List<ProjectSummaryResponse>> GetAllProjectsAsync(SearchRequest request, CancellationToken ct)
    {
        var query = projectAccess.ReadableProjects();
        var term = TextInput.Clean(request.Search);
        if (term.Length > 0)
        {
            query = query.Where(p => p.Name.Contains(term) || p.Description.Contains(term));
        }

        var projects = await query
            .OrderBy(p => p.Name)
            .Select(p => new { p.ID, p.Name, p.Description, ReleaseCount = p.Releases.Count, p.Modified })
            .ToListAsync(ct);
        var access = await projectAccess.GetAccessLookupAsync(ct);

        return projects.Select(p => new ProjectSummaryResponse
        {
            Id = p.ID,
            Name = p.Name,
            Description = p.Description,
            ReleaseCount = p.ReleaseCount,
            Modified = p.Modified,
            Access = access.Of(p.ID).ToResponse()
        }).ToList();
    }

    public async Task<ProjectResponse> GetProjectByIdAsync(IdRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var project = await unitOfWork.GetProjectAsync(request.Id, ct);
        var access = await projectAccess.EnsureAsync(project.ID, ProjectAccess.Read, ct);
        return project.ToResponse(access);
    }

    /// <summary>Anyone may create a project; the creator gets every right in it.</summary>
    public async Task<ProjectResponse> CreateProjectAsync(CreateProjectRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var name = TextInput.Clean(request.Name);
        await EnsureNameIsFreeAsync(name, excludeId: null, ct);

        var project = new Project { Name = name, Description = TextInput.Clean(request.Description) };
        unitOfWork.GetRepository<Project>().Add(project);
        await projectAccess.GrantFullAccessToCreatorAsync(project, ct);
        await unitOfWork.SaveAsync(ct);

        return project.ToResponse(ProjectAccess.Full);
    }

    public async Task<ProjectResponse> UpdateProjectAsync(UpdateProjectRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var project = await unitOfWork.GetProjectAsync(request.Id, ct);
        var access = await projectAccess.EnsureAsync(project.ID, ProjectAccess.Update, ct);
        unitOfWork.ExpectVersion(project, VersionToken.Decode(request.Version));
        var name = TextInput.Clean(request.Name);
        await EnsureNameIsFreeAsync(name, excludeId: project.ID, ct);

        project.Name = name;
        project.Description = TextInput.Clean(request.Description);
        await unitOfWork.SaveAsync(ct);

        return project.ToResponse(access);
    }

    public async Task DeleteProjectAsync(IdRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var project = await unitOfWork.GetProjectAsync(request.Id, ct);
        await projectAccess.EnsureAsync(project.ID, ProjectAccess.Delete, ct);
        await deletion.DeleteProjectAsync(project, ct);
        await unitOfWork.SaveAsync(ct);
    }

    /// <summary>Checks every project, also ones the user can't see: names are unique across the app.</summary>
    private async Task EnsureNameIsFreeAsync(string name, Guid? excludeId, CancellationToken ct)
    {
        var taken = await unitOfWork.GetRepository<Project>().TableNoTracking
            .AnyAsync(p => p.Name == name && p.ID != excludeId, ct);
        if (taken)
        {
            throw new DomainConflictException($"A project named '{name}' already exists.");
        }
    }
}
