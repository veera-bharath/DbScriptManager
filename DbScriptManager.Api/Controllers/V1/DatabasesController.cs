using Asp.Versioning;
using DbScriptManager.Application.Services.Bundles;
using DbScriptManager.Application.Services.Databases;
using DbScriptManager.Domain.Constants;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbScriptManager.Api.Controllers.V1;

/// <summary>Target databases (labels such as "AuthDB") inside a release, and their combined script file.</summary>
[Route("v{version:apiVersion}/[controller]")]
[ApiController]
[ApiVersion("1.0")]
[Authorize]
public class DatabasesController(IDatabaseServices databaseServices, IBundleServices bundleServices) : ControllerBase
{
    /// <summary>Databases of a release. <c>Id</c> is the release id.</summary>
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<List<DatabaseSummaryResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDatabasesByRelease([FromBody] IdRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await databaseServices.GetDatabasesByReleaseAsync(request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<DatabaseResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDatabaseById([FromBody] IdRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await databaseServices.GetDatabaseByIdAsync(request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<DatabaseResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateDatabase([FromBody] CreateDatabaseRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await databaseServices.CreateDatabaseAsync(request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<DatabaseResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateDatabase([FromBody] UpdateDatabaseRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await databaseServices.UpdateDatabaseAsync(request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteDatabase([FromBody] IdRequest request, CancellationToken ct)
    {
        await databaseServices.DeleteDatabaseAsync(request, ct);
        return Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, true));
    }

    /// <summary>All scripts of the database in execution order, joined into one .sql file with the standard delimiters.</summary>
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<BundleResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBundle([FromBody] BundleRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await bundleServices.GetBundleAsync(request, ct)));
}
