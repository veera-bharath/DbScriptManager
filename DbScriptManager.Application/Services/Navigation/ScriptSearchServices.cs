using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Application.Services.Projects;
using DbScriptManager.Domain.Entities;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Application.Services.Navigation;

public class ScriptSearchServices(IUnitOfWork unitOfWork, IProjectAccessServices projectAccess) : IScriptSearchServices
{
    public async Task<List<ScriptSearchResultResponse>> SearchScriptsAsync(SearchScriptsRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var term = TextInput.Clean(request.Query);

        var readableProjectIds = projectAccess.ReadableProjects().Select(p => p.ID);
        var scripts = unitOfWork.GetRepository<Script>().TableNoTracking
            .Where(s => readableProjectIds.Contains(s.TargetDatabase.Release.ProjectID))
            .Where(s => s.Name.Contains(term) || s.Description.Contains(term) || s.Content.Contains(term));
        if (request.ProjectId is { } projectId)
        {
            scripts = scripts.Where(s => s.TargetDatabase.Release.ProjectID == projectId);
        }

        return await scripts
            .OrderBy(s => s.TargetDatabase.Release.Project.Name)
            .ThenBy(s => s.TargetDatabase.Release.Name)
            .ThenBy(s => s.TargetDatabase.Name)
            .ThenBy(s => s.SortOrder)
            .Take(request.MaxResults)
            .Select(s => new ScriptSearchResultResponse
            {
                ScriptId = s.ID,
                ScriptName = s.Name,
                Description = s.Description,
                SortOrder = s.SortOrder,
                DatabaseId = s.TargetDatabaseID,
                DatabaseName = s.TargetDatabase.Name,
                ReleaseId = s.TargetDatabase.ReleaseID,
                ReleaseName = s.TargetDatabase.Release.Name,
                ReleaseStatus = s.TargetDatabase.Release.Status,
                ProjectId = s.TargetDatabase.Release.ProjectID,
                ProjectName = s.TargetDatabase.Release.Project.Name
            })
            .ToListAsync(ct);
    }
}
