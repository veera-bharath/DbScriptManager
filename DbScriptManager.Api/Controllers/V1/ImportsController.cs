using Asp.Versioning;
using DbScriptManager.Application.Services.Imports;
using DbScriptManager.Domain.Constants;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbScriptManager.Api.Controllers.V1;

/// <summary>Imports data from the original browser-only app (Admin only).</summary>
[Route("v{version:apiVersion}/[controller]")]
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Authorize(Roles = GeneralConstants.Roles.Admin)]
public class ImportsController(ILegacyImportServices importServices) : ControllerBase
{
    /// <summary>Adds a legacy JSON backup. Projects whose name already exists are skipped and listed.</summary>
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<ImportResultResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ImportLegacyBackup([FromBody] LegacyBackupRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await importServices.ImportLegacyBackupAsync(request, ct)));
}
