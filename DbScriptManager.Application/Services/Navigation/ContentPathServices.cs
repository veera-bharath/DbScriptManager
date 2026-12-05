using System.Linq.Expressions;
using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Application.Services.Projects;
using DbScriptManager.Domain.Entities;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Application.Services.Navigation;

public class ContentPathServices(IUnitOfWork unitOfWork, IProjectAccessServices projectAccess) : IContentPathServices
{
    private const char Separator = '/';
    private const int MaxSegments = 4;
    private const int MaxNamesInError = 50;

    public async Task<ContentPathResponse> ResolvePathAsync(ContentPathRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var names = request.Path.Split(Separator, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (names.Length is 0 or > MaxSegments)
        {
            throw DomainBadRequestsException.ForField(
                "Path", "Use Project, Project/Release, Project/Release/Database or Project/Release/Database/Script.");
        }

        var project = await FindByNameAsync(
            projectAccess.ReadableProjects(), names[0], p => p.Name == names[0], p => p.Name,
            "project", ct);
        var path = new ContentPathResponse { ProjectId = project.ID, ProjectName = project.Name };
        if (names.Length == 1)
        {
            return path;
        }

        var release = await FindByNameAsync(
            unitOfWork.GetRepository<Release>().TableNoTracking.Where(r => r.ProjectID == project.ID), names[1],
            r => r.Name == names[1], r => r.Name, $"release in project '{project.Name}'", ct);
        path = WithRelease(path, release);
        if (names.Length == 2)
        {
            return path;
        }

        var database = await FindByNameAsync(
            unitOfWork.GetRepository<TargetDatabase>().TableNoTracking.Where(d => d.ReleaseID == release.ID), names[2],
            d => d.Name == names[2], d => d.Name, $"database in release '{release.Name}'", ct);
        path = WithDatabase(path, database);
        if (names.Length == 3)
        {
            return path;
        }

        var script = await FindByNameAsync(
            unitOfWork.GetRepository<Script>().TableNoTracking.Where(s => s.TargetDatabaseID == database.ID), names[3],
            s => s.Name == names[3], s => s.Name, $"script in database '{database.Name}'", ct);
        return WithScript(path, script);
    }

    /// <summary>The item with the name; otherwise fails listing the names that exist, so the caller can correct itself.</summary>
    private static async Task<T> FindByNameAsync<T>(
        IQueryable<T> candidates,
        string name,
        Expression<Func<T, bool>> hasName,
        Expression<Func<T, string>> nameOf,
        string description,
        CancellationToken ct)
    {
        var match = await candidates.FirstOrDefaultAsync(hasName, ct);
        if (match is not null)
        {
            return match;
        }

        var existing = await candidates.Select(nameOf).OrderBy(n => n).Take(MaxNamesInError).ToListAsync(ct);
        var available = existing.Count == 0 ? "there are none" : $"available: {string.Join(", ", existing)}";
        throw new DomainBadRequestsException($"No {description} named '{name}' ({available}).");
    }

    private static ContentPathResponse WithRelease(ContentPathResponse path, Release release) => new()
    {
        ProjectId = path.ProjectId,
        ProjectName = path.ProjectName,
        ReleaseId = release.ID,
        ReleaseName = release.Name,
        ReleaseStatus = release.Status
    };

    private static ContentPathResponse WithDatabase(ContentPathResponse path, TargetDatabase database) => new()
    {
        ProjectId = path.ProjectId,
        ProjectName = path.ProjectName,
        ReleaseId = path.ReleaseId,
        ReleaseName = path.ReleaseName,
        ReleaseStatus = path.ReleaseStatus,
        DatabaseId = database.ID,
        DatabaseName = database.Name
    };

    private static ContentPathResponse WithScript(ContentPathResponse path, Script script) => new()
    {
        ProjectId = path.ProjectId,
        ProjectName = path.ProjectName,
        ReleaseId = path.ReleaseId,
        ReleaseName = path.ReleaseName,
        ReleaseStatus = path.ReleaseStatus,
        DatabaseId = path.DatabaseId,
        DatabaseName = path.DatabaseName,
        ScriptId = script.ID,
        ScriptName = script.Name
    };
}
