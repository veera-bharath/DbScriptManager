namespace DbScriptManager.Api.Class;

/// <summary>
/// The refresh token lives only in this cookie: HttpOnly (no script access), Secure (HTTPS only),
/// SameSite=Strict, and sent only to the Auth endpoints.
/// </summary>
public static class RefreshTokenCookie
{
    public const string Name = "dsm_refresh";
    public const string Path = "/v1/Auth";

    public static void Write(HttpResponse response, string value, DateTime expiresAt) =>
        response.Cookies.Append(Name, value, CreateOptions(expiresAt));

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public static void Delete(HttpResponse response) =>
        response.Cookies.Delete(Name, CreateOptions(expiresAt: null));

    private static CookieOptions CreateOptions(DateTime? expiresAt) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = Path,
        Expires = expiresAt
    };
}
