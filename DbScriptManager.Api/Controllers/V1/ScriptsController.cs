using Asp.Versioning;
using DbScriptManager.Application.Services.Scripts;
using DbScriptManager.Domain.Constants;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbScriptManager.Api.Controllers.V1;

[Route("v{version:apiVersion}/[controller]")]
[ApiController]
[ApiVersion("1.0")]
[Authorize]
public class ScriptsController(IScriptServices scriptServices) : ControllerBase
{
    /// <summary>Scripts of a database in execution order, without their SQL. <c>Id</c> is the database id.</summary>
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<List<ScriptSummaryResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetScriptsByDatabase([FromBody] IdRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await scriptServices.GetScriptsByDatabaseAsync(request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<ScriptResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetScriptById([FromBody] IdRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await scriptServices.GetScriptByIdAsync(request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<ScriptResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateScript([FromBody] CreateScriptRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await scriptServices.CreateScriptAsync(request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<ScriptResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateScript([FromBody] UpdateScriptRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await scriptServices.UpdateScriptAsync(request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteScript([FromBody] IdRequest request, CancellationToken ct)
    {
        await scriptServices.DeleteScriptAsync(request, ct);
        return Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, true));
    }

    /// <summary>Sets a new execution order; the list must contain every script of the database once.</summary>
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<List<ScriptSummaryResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ReorderScripts([FromBody] ReorderScriptsRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await scriptServices.ReorderScriptsAsync(request, ct)));

    /// <summary>Saved versions of the script, newest first: who changed it, when, and through which client.</summary>
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<List<ScriptRevisionResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetScriptHistory([FromBody] IdRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await scriptServices.GetScriptHistoryAsync(request, ct)));

    /// <summary>One saved version of the script, with its SQL.</summary>
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<ScriptRevisionDetailResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetScriptRevision([FromBody] ScriptRevisionRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await scriptServices.GetScriptRevisionAsync(request, ct)));

    /// <summary>Makes a saved version current again; the restore is recorded as a new version.</summary>
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<ScriptResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RestoreScriptRevision([FromBody] RestoreScriptRevisionRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await scriptServices.RestoreScriptRevisionAsync(request, ct)));
}
