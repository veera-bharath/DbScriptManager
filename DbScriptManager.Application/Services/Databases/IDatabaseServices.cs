using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Application.Services.Databases;

/// <summary>Target databases (labels such as "AuthDB") inside a release.</summary>
public interface IDatabaseServices
{
    /// <param name="request">Id of the release.</param>
    Task<List<DatabaseSummaryResponse>> GetDatabasesByReleaseAsync(IdRequest request, CancellationToken ct);

    Task<DatabaseResponse> GetDatabaseByIdAsync(IdRequest request, CancellationToken ct);

    Task<DatabaseResponse> CreateDatabaseAsync(CreateDatabaseRequest request, CancellationToken ct);

    Task<DatabaseResponse> UpdateDatabaseAsync(UpdateDatabaseRequest request, CancellationToken ct);

    Task DeleteDatabaseAsync(IdRequest request, CancellationToken ct);
}
