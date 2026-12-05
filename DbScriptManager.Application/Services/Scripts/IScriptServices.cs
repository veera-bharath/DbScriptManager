using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Application.Services.Scripts;

public interface IScriptServices
{
    /// <param name="request">Id of the database. Scripts come in execution order, without their SQL.</param>
    Task<List<ScriptSummaryResponse>> GetScriptsByDatabaseAsync(IdRequest request, CancellationToken ct);

    Task<ScriptResponse> GetScriptByIdAsync(IdRequest request, CancellationToken ct);

    Task<ScriptResponse> CreateScriptAsync(CreateScriptRequest request, CancellationToken ct);

    Task<ScriptResponse> UpdateScriptAsync(UpdateScriptRequest request, CancellationToken ct);

    /// <summary>Soft-deletes the script and renumbers the rest.</summary>
    Task DeleteScriptAsync(IdRequest request, CancellationToken ct);

    Task<List<ScriptSummaryResponse>> ReorderScriptsAsync(ReorderScriptsRequest request, CancellationToken ct);

    /// <summary>Saved versions of a script, newest first (without their SQL).</summary>
    Task<List<ScriptRevisionResponse>> GetScriptHistoryAsync(IdRequest request, CancellationToken ct);

    /// <summary>One saved version with its SQL, e.g. to compare it with another.</summary>
    Task<ScriptRevisionDetailResponse> GetScriptRevisionAsync(ScriptRevisionRequest request, CancellationToken ct);

    /// <summary>
    /// Makes a saved version current again. The restore itself is recorded as a new version,
    /// so history only grows and the restore can be undone the same way.
    /// </summary>
    Task<ScriptResponse> RestoreScriptRevisionAsync(RestoreScriptRevisionRequest request, CancellationToken ct);
}
