using System.Security.Claims;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Domain.Constants;
using Microsoft.AspNetCore.Http;

namespace DbScriptManager.Infrastructure.Identity;

/// <summary>Reads the caller from the current HTTP request; outside a request the app itself is the actor.</summary>
public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    /// <summary>The Angular app sends "X-Client: web" so its changes are recorded as UI changes.</summary>
    public const string ClientHeader = "X-Client";
    public const string WebClient = "web";

    private HttpContext? Context => httpContextAccessor.HttpContext;
    private ClaimsPrincipal? Principal => Context?.User;
    private bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId =>
        Guid.TryParse(Principal?.FindFirstValue(GeneralConstants.ClaimTypes.UserId), out var id) ? id : null;

    public string UserName => (Context, IsAuthenticated) switch
    {
        (null, _) => GeneralConstants.SystemActor,
        (_, true) => Principal!.FindFirstValue(GeneralConstants.ClaimTypes.UserName) ?? GeneralConstants.AnonymousActor,
        _ => GeneralConstants.AnonymousActor
    };

    public bool IsAdmin =>
        IsAuthenticated && Principal!.FindFirstValue(GeneralConstants.ClaimTypes.Role) == GeneralConstants.Roles.Admin;

    public ChangeSource Source => Context switch
    {
        null => ChangeSource.System,
        _ when Context.Request.Path.StartsWithSegments(GeneralConstants.McpPath) => ChangeSource.Mcp,
        _ when Context.Request.Headers[ClientHeader] == WebClient => ChangeSource.Ui,
        _ => ChangeSource.Api
    };
}
