using Asp.Versioning;
using DbScriptManager.Application.Services.Releases;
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
public class ReleasesController(IReleaseServices releaseServices) : ControllerBase
{
    /// <summary>Releases of a project, newest first. <c>Id</c> is the project id.</summary>
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<List<ReleaseSummaryResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReleasesByProject([FromBody] IdRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await releaseServices.GetReleasesByProjectAsync(request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<ReleaseResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReleaseById([FromBody] IdRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await releaseServices.GetReleaseByIdAsync(request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<ReleaseResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateRelease([FromBody] CreateReleaseRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await releaseServices.CreateReleaseAsync(request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<ReleaseResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateRelease([FromBody] UpdateReleaseRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await releaseServices.UpdateReleaseAsync(request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteRelease([FromBody] IdRequest request, CancellationToken ct)
    {
        await releaseServices.DeleteReleaseAsync(request, ct);
        return Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, true));
    }

    /// <summary>Marks the release Completed; its databases and scripts are then read-only.</summary>
    [HttpPost("[action]")]
    [Authorize(Roles = GeneralConstants.Roles.ReleaseManagers)]
    [ProducesResponseType<ResponseModel<ReleaseResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CompleteRelease([FromBody] IdRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await releaseServices.CompleteReleaseAsync(request, ct)));

    /// <summary>Makes a completed release editable again.</summary>
    [HttpPost("[action]")]
    [Authorize(Roles = GeneralConstants.Roles.ReleaseManagers)]
    [ProducesResponseType<ResponseModel<ReleaseResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ReopenRelease([FromBody] IdRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await releaseServices.ReopenReleaseAsync(request, ct)));
}
