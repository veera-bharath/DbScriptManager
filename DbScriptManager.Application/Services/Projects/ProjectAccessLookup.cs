namespace DbScriptManager.Application.Services.Projects;

/// <summary>The current user's rights per project, loaded once for a list of projects.</summary>
public sealed class ProjectAccessLookup(bool hasAccessToEverything, IReadOnlyDictionary<Guid, ProjectAccess> grants)
{
    public ProjectAccess Of(Guid projectId) =>
        hasAccessToEverything ? ProjectAccess.Full : grants.GetValueOrDefault(projectId);
}
