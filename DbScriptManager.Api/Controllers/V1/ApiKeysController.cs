using System.Security.Claims;
using Asp.Versioning;
using DbScriptManager.Application.Services.ApiKeys;
using DbScriptManager.Domain.Constants;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbScriptManager.Api.Controllers.V1;

/// <summary>
/// The signed-in user's personal API keys (for MCP clients and scripts).
/// Only reachable with a password sign-in, so a leaked key can't be used to create more keys.
/// </summary>
[Route("v{version:apiVersion}/[controller]")]
[ApiController]
[ApiVersion("1.0")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class ApiKeysController(IApiKeyServices apiKeyServices) : ControllerBase
{
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<List<ApiKeyResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyApiKeys(CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await apiKeyServices.GetMyApiKeysAsync(CurrentUserId, ct)));

    /// <summary>Creates a key. The full key is in this response only; store it right away.</summary>
    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<CreatedApiKeyResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateApiKey([FromBody] CreateApiKeyRequest request, CancellationToken ct) =>
        Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, await apiKeyServices.CreateApiKeyAsync(CurrentUserId, request, ct)));

    [HttpPost("[action]")]
    [ProducesResponseType<ResponseModel<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RevokeApiKey([FromBody] IdRequest request, CancellationToken ct)
    {
        await apiKeyServices.RevokeApiKeyAsync(CurrentUserId, request, ct);
        return Ok(ResponseModel.SuccessResponse(GeneralConstants.Success, true));
    }

    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(GeneralConstants.ClaimTypes.UserId), out var id)
            ? id
            : throw new DomainUnauthorizedException(GeneralConstants.SessionExpired);
}
