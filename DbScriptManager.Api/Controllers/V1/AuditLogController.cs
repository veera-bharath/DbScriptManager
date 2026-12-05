using Asp.Versioning;
using DbScriptManager.Application.Services.Audit;
using DbScriptManager.Domain.Constants;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbScriptManager.Api.Controllers.V1;

/// <summary>Who changed what, from the web app, the API or an AI assistant (Admin only).</summary>
[Route("v{version:apiVersion}/[controller]")]
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Authorize(Roles = GeneralConstants.Roles.Admin)]
public class AuditLogController(IAuditLogServices auditLogServices) : ControllerBase
{
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<AuditLogPageResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAuditLog([FromBody] AuditLogRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await auditLogServices.GetAuditLogAsync(request, ct)));
}
