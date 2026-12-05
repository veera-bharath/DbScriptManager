using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Application.Services.Audit;

public interface IAuditLogServices
{
    /// <summary>One page of audit entries matching the filters, newest first, with the total number of matches.</summary>
    Task<AuditLogPageResponse> GetAuditLogAsync(AuditLogRequest request, CancellationToken ct);
}
