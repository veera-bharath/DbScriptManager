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

namespace DbScriptManager.Application.Services.Databases;

public class DatabaseServices(IUnitOfWork unitOfWork, IContentDeletionServices deletion, IProjectAccessServices projectAccess)
    : IDatabaseServices
{
    public async Task<List<DatabaseSummaryResponse>> GetDatabasesByReleaseAsync(IdRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var release = await unitOfWork.GetReleaseAsync(request.Id, ct);
        await projectAccess.EnsureAsync(release.ProjectID, ProjectAccess.Read, ct);

        return await unitOfWork.GetRepository<TargetDatabase>().TableNoTracking
            .Where(d => d.ReleaseID == request.Id)
            .OrderBy(d => d.Name)
            .Select(d => new DatabaseSummaryResponse
            {
                Id = d.ID,
                Name = d.Name,
                Description = d.Description,
                ScriptCount = d.Scripts.Count,
                Modified = d.Modified
            })
            .ToListAsync(ct);
    }

    public async Task<DatabaseResponse> GetDatabaseByIdAsync(IdRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var database = await unitOfWork.GetDatabaseAsync(request.Id, ct);
        var access = await projectAccess.EnsureAsync(database.Release.ProjectID, ProjectAccess.Read, ct);
        return database.ToResponse(access);
    }

    public async Task<DatabaseResponse> CreateDatabaseAsync(CreateDatabaseRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var release = await unitOfWork.GetReleaseAsync(request.ReleaseId, ct);
        var access = await projectAccess.EnsureAsync(release.ProjectID, ProjectAccess.Create, ct);
        release.EnsureEditable();
        var name = TextInput.Clean(request.Name);
        await EnsureNameIsFreeAsync(release.ID, name, excludeId: null, ct);

        var database = new TargetDatabase { ReleaseID = release.ID, Release = release, Name = name, Description = TextInput.Clean(request.Description) };
        unitOfWork.GetRepository<TargetDatabase>().Add(database);
        await unitOfWork.SaveAsync(ct);

        return database.ToResponse(access);
    }

    public async Task<DatabaseResponse> UpdateDatabaseAsync(UpdateDatabaseRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var database = await unitOfWork.GetDatabaseAsync(request.Id, ct);
        var access = await projectAccess.EnsureAsync(database.Release.ProjectID, ProjectAccess.Update, ct);
        database.Release.EnsureEditable();
        unitOfWork.ExpectVersion(database, VersionToken.Decode(request.Version));
        var name = TextInput.Clean(request.Name);
        await EnsureNameIsFreeAsync(database.ReleaseID, name, excludeId: database.ID, ct);

        database.Name = name;
        database.Description = TextInput.Clean(request.Description);
        await unitOfWork.SaveAsync(ct);

        return database.ToResponse(access);
    }

    public async Task DeleteDatabaseAsync(IdRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var database = await unitOfWork.GetDatabaseAsync(request.Id, ct);
        await projectAccess.EnsureAsync(database.Release.ProjectID, ProjectAccess.Delete, ct);
        await deletion.DeleteDatabaseAsync(database, ct);
        await unitOfWork.SaveAsync(ct);
    }

    private async Task EnsureNameIsFreeAsync(Guid releaseId, string name, Guid? excludeId, CancellationToken ct)
    {
        var taken = await unitOfWork.GetRepository<TargetDatabase>().TableNoTracking
            .AnyAsync(d => d.ReleaseID == releaseId && d.Name == name && d.ID != excludeId, ct);
        if (taken)
        {
            throw new DomainConflictException($"This release already has a database named '{name}'.");
        }
    }
}
