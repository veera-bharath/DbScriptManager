using DbScriptManager.Domain.Entities;

namespace DbScriptManager.Application.Services.Common;

/// <summary>
/// Soft-deletes an item and everything beneath it. Refuses when a completed release would be affected.
/// Callers save the changes.
/// </summary>
public interface IContentDeletionServices
{
    Task DeleteProjectAsync(Project project, CancellationToken ct);

    Task DeleteReleaseAsync(Release release, CancellationToken ct);

    /// <summary>Requires <see cref="TargetDatabase.Release"/> to be loaded.</summary>
    Task DeleteDatabaseAsync(TargetDatabase database, CancellationToken ct);
}
