using Asp.Versioning;
using DbScriptManager.Application.Services.Projects;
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
public class ProjectsController(IProjectServices projectServices) : ControllerBase
{
    /// <summary>All projects, optionally filtered by a search term on name and description.</summary>
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<List<ProjectSummaryResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllProjects([FromBody] SearchRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await projectServices.GetAllProjectsAsync(request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<ProjectResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProjectById([FromBody] IdRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await projectServices.GetProjectByIdAsync(request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<ProjectResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateProject([FromBody] CreateProjectRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await projectServices.CreateProjectAsync(request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<ProjectResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateProject([FromBody] UpdateProjectRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await projectServices.UpdateProjectAsync(request, ct)));

    /// <summary>Soft-deletes the project with everything in it. Refused when it contains a completed release.</summary>
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteProject([FromBody] IdRequest request, CancellationToken ct)
    {
        await projectServices.DeleteProjectAsync(request, ct);
        return Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, true));
    }
}
