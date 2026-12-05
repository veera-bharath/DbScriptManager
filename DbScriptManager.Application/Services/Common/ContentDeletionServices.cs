using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Application.Services.Common;

public class ContentDeletionServices(IUnitOfWork unitOfWork) : IContentDeletionServices
{
    public async Task DeleteProjectAsync(Project project, CancellationToken ct)
    {
        var releases = await unitOfWork.GetRepository<Release>().Table
            .Where(r => r.ProjectID == project.ID)
            .ToListAsync(ct);
        foreach (var release in releases)
        {
            await DeleteReleaseAsync(release, ct);
        }

        project.IsDeleted = true;
    }

    public async Task DeleteReleaseAsync(Release release, CancellationToken ct)
    {
        release.EnsureEditable();

        var databases = await unitOfWork.GetRepository<TargetDatabase>().Table
            .Where(d => d.ReleaseID == release.ID)
            .ToListAsync(ct);
        foreach (var database in databases)
        {
            await DeleteDatabaseContentsAsync(database, ct);
        }

        release.IsDeleted = true;
    }

    public async Task DeleteDatabaseAsync(TargetDatabase database, CancellationToken ct)
    {
        database.Release.EnsureEditable();
        await DeleteDatabaseContentsAsync(database, ct);
    }

    private async Task DeleteDatabaseContentsAsync(TargetDatabase database, CancellationToken ct)
    {
        var scripts = await unitOfWork.GetRepository<Script>().Table
            .Where(s => s.TargetDatabaseID == database.ID)
            .ToListAsync(ct);
        foreach (var script in scripts)
        {
            script.IsDeleted = true;
        }

        database.IsDeleted = true;
    }
}
