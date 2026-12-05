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

namespace DbScriptManager.Application.Services.Scripts;

public class ScriptServices(
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    TimeProvider timeProvider,
    IProjectAccessServices projectAccess) : IScriptServices
{
    public async Task<List<ScriptSummaryResponse>> GetScriptsByDatabaseAsync(IdRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var database = await unitOfWork.GetDatabaseAsync(request.Id, ct);
        await EnsureAsync(database, ProjectAccess.Read, ct);

        return await unitOfWork.GetRepository<Script>().TableNoTracking
            .Where(s => s.TargetDatabaseID == request.Id)
            .OrderBy(s => s.SortOrder)
            .Select(s => new ScriptSummaryResponse
            {
                Id = s.ID,
                Name = s.Name,
                Description = s.Description,
                SortOrder = s.SortOrder,
                Modified = s.Modified,
                ModifiedBy = s.ModifiedBy
            })
            .ToListAsync(ct);
    }

    public async Task<ScriptResponse> GetScriptByIdAsync(IdRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var script = await unitOfWork.GetScriptAsync(request.Id, ct);
        await EnsureAsync(script.TargetDatabase, ProjectAccess.Read, ct);
        return script.ToResponse();
    }

    public async Task<ScriptResponse> CreateScriptAsync(CreateScriptRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var database = await unitOfWork.GetDatabaseAsync(request.DatabaseId, ct);
        await EnsureAsync(database, ProjectAccess.Create, ct);
        database.Release.EnsureEditable();

        var script = new Script
        {
            TargetDatabaseID = database.ID,
            TargetDatabase = database,
            Name = TextInput.Clean(request.Name),
            Description = TextInput.Clean(request.Description),
            Content = request.Content
        };
        ScriptOrdering.Insert(await LoadOrderedAsync(database.ID, ct), script, request.Position);
        unitOfWork.GetRepository<Script>().Add(script);
        unitOfWork.GetRepository<ScriptRevision>().Add(CreateRevision(script, revisionNumber: 1));
        await unitOfWork.SaveAsync(ct);

        return script.ToResponse();
    }

    public async Task<ScriptResponse> UpdateScriptAsync(UpdateScriptRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var script = await unitOfWork.GetScriptAsync(request.Id, ct);
        await EnsureAsync(script.TargetDatabase, ProjectAccess.Update, ct);
        script.TargetDatabase.Release.EnsureEditable();
        unitOfWork.ExpectVersion(script, VersionToken.Decode(request.Version));

        var values = new ScriptValues(TextInput.Clean(request.Name), TextInput.Clean(request.Description), request.Content);
        return await SaveChangesAsync(script, values, restoredFrom: null, ct);
    }

    public async Task DeleteScriptAsync(IdRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var script = await unitOfWork.GetScriptAsync(request.Id, ct);
        await EnsureAsync(script.TargetDatabase, ProjectAccess.Delete, ct);
        script.TargetDatabase.Release.EnsureEditable();

        script.IsDeleted = true;
        var remaining = (await LoadOrderedAsync(script.TargetDatabaseID, ct)).Where(s => s.ID != script.ID).ToList();
        ScriptOrdering.Renumber(remaining);
        await unitOfWork.SaveAsync(ct);
    }

    public async Task<List<ScriptSummaryResponse>> ReorderScriptsAsync(ReorderScriptsRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var database = await unitOfWork.GetDatabaseAsync(request.DatabaseId, ct);
        await EnsureAsync(database, ProjectAccess.Update, ct);
        database.Release.EnsureEditable();

        ScriptOrdering.ApplyOrder(await LoadOrderedAsync(database.ID, ct), request.ScriptIds);
        await unitOfWork.SaveAsync(ct);

        return await GetScriptsByDatabaseAsync(new IdRequest { Id = database.ID }, ct);
    }

    public async Task<List<ScriptRevisionResponse>> GetScriptHistoryAsync(IdRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var script = await unitOfWork.GetScriptAsync(request.Id, ct);
        await EnsureAsync(script.TargetDatabase, ProjectAccess.Read, ct);

        return await unitOfWork.GetRepository<ScriptRevision>().TableNoTracking
            .Where(r => r.ScriptID == request.Id)
            .OrderByDescending(r => r.RevisionNumber)
            .Select(r => new ScriptRevisionResponse
            {
                RevisionNumber = r.RevisionNumber,
                Name = r.Name,
                ChangedBy = r.ChangedBy,
                ChangedAt = r.ChangedAt,
                ChangeSource = r.ChangeSource,
                RestoredFromRevision = r.RestoredFromRevision
            })
            .ToListAsync(ct);
    }

    public async Task<ScriptRevisionDetailResponse> GetScriptRevisionAsync(ScriptRevisionRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var script = await unitOfWork.GetScriptAsync(request.ScriptId, ct);
        await EnsureAsync(script.TargetDatabase, ProjectAccess.Read, ct);
        return (await FindRevisionAsync(request, ct)).ToResponse();
    }

    public async Task<ScriptResponse> RestoreScriptRevisionAsync(RestoreScriptRevisionRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var script = await unitOfWork.GetScriptAsync(request.ScriptId, ct);
        await EnsureAsync(script.TargetDatabase, ProjectAccess.Update, ct);
        script.TargetDatabase.Release.EnsureEditable();
        unitOfWork.ExpectVersion(script, VersionToken.Decode(request.Version));

        var revision = await FindRevisionAsync(request, ct);
        var values = new ScriptValues(revision.Name, revision.Description, revision.Content);
        return await SaveChangesAsync(script, values, restoredFrom: revision.RevisionNumber, ct);
    }

    /// <summary>Applies the values and records them as a new revision. Does nothing when nothing changed.</summary>
    private async Task<ScriptResponse> SaveChangesAsync(Script script, ScriptValues values, int? restoredFrom, CancellationToken ct)
    {
        var changed = script.Name != values.Name || script.Description != values.Description || script.Content != values.Content;
        if (!changed)
        {
            return script.ToResponse();
        }

        script.Name = values.Name;
        script.Description = values.Description;
        script.Content = values.Content;
        var revision = CreateRevision(script, await NextRevisionNumberAsync(script.ID, ct), restoredFrom);
        unitOfWork.GetRepository<ScriptRevision>().Add(revision);
        await unitOfWork.SaveAsync(ct);

        return script.ToResponse();
    }

    /// <summary>The script itself must already be loaded and its access checked.</summary>
    private async Task<ScriptRevision> FindRevisionAsync(ScriptRevisionRequest request, CancellationToken ct) =>
        await unitOfWork.GetRepository<ScriptRevision>().TableNoTracking
            .FirstOrDefaultAsync(r => r.ScriptID == request.ScriptId && r.RevisionNumber == request.RevisionNumber, ct)
        ?? throw new DomainNotFoundException($"Revision {request.RevisionNumber} of script", request.ScriptId);

    /// <summary>Requires <see cref="TargetDatabase.Release"/> to be loaded.</summary>
    private Task<ProjectAccess> EnsureAsync(TargetDatabase database, ProjectAccess required, CancellationToken ct) =>
        projectAccess.EnsureAsync(database.Release.ProjectID, required, ct);

    private Task<List<Script>> LoadOrderedAsync(Guid databaseId, CancellationToken ct) =>
        unitOfWork.GetRepository<Script>().Table
            .Where(s => s.TargetDatabaseID == databaseId)
            .OrderBy(s => s.SortOrder)
            .ToListAsync(ct);

    private async Task<int> NextRevisionNumberAsync(Guid scriptId, CancellationToken ct)
    {
        var latest = await unitOfWork.GetRepository<ScriptRevision>().TableNoTracking
            .Where(r => r.ScriptID == scriptId)
            .MaxAsync(r => (int?)r.RevisionNumber, ct);
        return (latest ?? 0) + 1;
    }

    private ScriptRevision CreateRevision(Script script, int revisionNumber, int? restoredFrom = null) => new()
    {
        ScriptID = script.ID,
        RevisionNumber = revisionNumber,
        Name = script.Name,
        Description = script.Description,
        Content = script.Content,
        ChangedBy = currentUser.UserName,
        ChangedAt = timeProvider.UtcNow(),
        ChangeSource = currentUser.Source,
        RestoredFromRevision = restoredFrom
    };

    private sealed record ScriptValues(string Name, string Description, string Content);
}
