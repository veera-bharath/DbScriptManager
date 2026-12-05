using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Application.Services.Releases;

public interface IReleaseServices
{
    /// <param name="request">Id of the project.</param>
    Task<List<ReleaseSummaryResponse>> GetReleasesByProjectAsync(IdRequest request, CancellationToken ct);

    Task<ReleaseResponse> GetReleaseByIdAsync(IdRequest request, CancellationToken ct);

    Task<ReleaseResponse> CreateReleaseAsync(CreateReleaseRequest request, CancellationToken ct);

    Task<ReleaseResponse> UpdateReleaseAsync(UpdateReleaseRequest request, CancellationToken ct);

    Task DeleteReleaseAsync(IdRequest request, CancellationToken ct);

    /// <summary>Freezes the release. Callers must check the user may manage releases.</summary>
    Task<ReleaseResponse> CompleteReleaseAsync(IdRequest request, CancellationToken ct);

    /// <summary>Makes a completed release editable again. Callers must check the user may manage releases.</summary>
    Task<ReleaseResponse> ReopenReleaseAsync(IdRequest request, CancellationToken ct);
}
