using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Application.Services.Bundles;

/// <summary>Produces the single deployable .sql file for a target database.</summary>
public interface IBundleServices
{
    Task<BundleResponse> GetBundleAsync(BundleRequest request, CancellationToken ct);
}
