using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Application.Services.Common;
using DbScriptManager.Application.Services.Projects;
using DbScriptManager.Domain.Entities;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Application.Services.Bundles;

public class BundleServices(IUnitOfWork unitOfWork, IProjectAccessServices projectAccess) : IBundleServices
{
    public async Task<BundleResponse> GetBundleAsync(BundleRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var database = await unitOfWork.GetDatabaseAsync(request.DatabaseId, ct);
        await projectAccess.EnsureAsync(database.Release.ProjectID, ProjectAccess.Read, ct);
        var scripts = await unitOfWork.GetRepository<Script>().TableNoTracking
            .Where(s => s.TargetDatabaseID == database.ID)
            .OrderBy(s => s.SortOrder)
            .Select(s => new BundleItem(s.Name, s.Content))
            .ToListAsync(ct);

        return new BundleResponse
        {
            FileName = BundleFileName.Create(
                database.Release.Project.Name, database.Release.Name, database.Name, request.Environment),
            Content = ScriptBundleFormatter.Format(scripts)
        };
    }
}
