using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Application.Services.Navigation;

public interface IScriptSearchServices
{
    /// <summary>Scripts whose name, description or SQL contains the query, ordered by project, release, database and execution order.</summary>
    Task<List<ScriptSearchResultResponse>> SearchScriptsAsync(SearchScriptsRequest request, CancellationToken ct);
}
