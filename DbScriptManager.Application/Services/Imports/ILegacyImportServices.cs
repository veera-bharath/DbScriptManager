using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Application.Services.Imports;

/// <summary>
/// Adds the contents of an old browser-app backup. Nothing existing is changed or removed;
/// projects whose name is already taken are skipped. Everything is saved in one transaction.
/// Callers must check the current user is an Admin.
/// </summary>
public interface ILegacyImportServices
{
    Task<ImportResultResponse> ImportLegacyBackupAsync(LegacyBackupRequest request, CancellationToken ct);
}
