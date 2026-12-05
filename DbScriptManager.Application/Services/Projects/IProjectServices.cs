using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Application.Services.Projects;

public interface IProjectServices
{
    Task<List<ProjectSummaryResponse>> GetAllProjectsAsync(SearchRequest request, CancellationToken ct);

    Task<ProjectResponse> GetProjectByIdAsync(IdRequest request, CancellationToken ct);

    Task<ProjectResponse> CreateProjectAsync(CreateProjectRequest request, CancellationToken ct);

    Task<ProjectResponse> UpdateProjectAsync(UpdateProjectRequest request, CancellationToken ct);

    /// <summary>Soft-deletes the project with its releases, databases and scripts.</summary>
    Task DeleteProjectAsync(IdRequest request, CancellationToken ct);
}
