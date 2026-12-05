using Asp.Versioning;
using DbScriptManager.Application.Services.Users;
using DbScriptManager.Domain.Constants;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbScriptManager.Api.Controllers.V1;

/// <summary>User administration (Admin only).</summary>
[Route("v{version:apiVersion}/[controller]")]
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Authorize(Roles = GeneralConstants.Roles.Admin)]
public class UsersController(IUserServices userServices) : ControllerBase
{
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<List<UserResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllUsers(CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await userServices.GetAllUsersAsync(ct)));

    /// <summary>Creates a user with a temporary password they must change at first sign-in.</summary>
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<UserResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await userServices.CreateUserAsync(request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<UserResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateUser([FromBody] UpdateUserRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await userServices.UpdateUserAsync(request, ct)));

    /// <summary>Sets a temporary password, unlocks the account and signs the user out everywhere.</summary>
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        await userServices.ResetPasswordAsync(request, ct);
        return Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, true));
    }
}
