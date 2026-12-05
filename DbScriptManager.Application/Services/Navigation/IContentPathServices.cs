using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Application.Services.Navigation;

/// <summary>
/// Finds content by the names people use ("Shop/Release 2.4/AuthDB") instead of ids.
/// Name matching follows the database collation (case-insensitive on SQL Server).
/// </summary>
public interface IContentPathServices
{
    /// <summary>Throws not-found with the names that do exist at the level that didn't match.</summary>
    Task<ContentPathResponse> ResolvePathAsync(ContentPathRequest request, CancellationToken ct);
}
