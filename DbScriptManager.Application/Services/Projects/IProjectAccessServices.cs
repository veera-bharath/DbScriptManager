using DbScriptManager.Domain.Entities;

namespace DbScriptManager.Application.Services.Projects;

/// <summary>
/// The one place that decides what the current user may do in a project. Admins (and the app itself) may do
/// everything; everyone else needs a <see cref="ProjectPermission"/>. Without Read a project is treated as
/// non-existent, so its name isn't revealed.
/// </summary>
public interface IProjectAccessServices
{
    /// <summary>Projects the current user may see.</summary>
    IQueryable<Project> ReadableProjects();

    /// <summary>The current user's rights in every project, for lists.</summary>
    Task<ProjectAccessLookup> GetAccessLookupAsync(CancellationToken ct);

    /// <summary>
    /// Returns the current user's rights in the project. Throws not-found without Read,
    /// and forbidden without <paramref name="required"/>.
    /// </summary>
    Task<ProjectAccess> EnsureAsync(Guid projectId, ProjectAccess required, CancellationToken ct);

    /// <summary>Whoever creates a project may do everything in it. Saved with the caller's next save.</summary>
    Task GrantFullAccessToCreatorAsync(Project project, CancellationToken ct);
}
