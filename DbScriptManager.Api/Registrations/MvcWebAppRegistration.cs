using DbScriptManager.Mcp;

namespace DbScriptManager.Api.Registrations;

/// <summary>The request pipeline, in order. Also serves the built Angular app from wwwroot.</summary>
public class MvcWebAppRegistration : IWebApplicationRegistration
{
    /// <summary>
    /// Paths that are not API calls fall back to index.html, so deep links (e.g. /projects/123)
    /// load the Angular app, which then routes client-side.
    /// </summary>
    private const string ClientRoutes = @"{*path:regex(^(?!v\d+/|swagger|health|mcp).*$)}";

    public void RegisterPipelineComponents(WebApplication app, IWebHostEnvironment env)
    {
        if (!env.IsDevelopment())
        {
            app.UseHsts();
        }

        app.UseExceptionHandler(_ => { });
        app.UseHttpsRedirection();
        app.UseDefaultFiles();
        app.UseStaticFiles();
        app.UseSwaggerInDevelopment(env);

        // Explicitly after static files: otherwise routing runs first, the SPA fallback claims
        // requests for .js/.css files, and the static file middleware skips them.
        app.UseRouting();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();
        app.MapScriptManagerMcp();
        app.MapHealthChecks("/health").AllowAnonymous();
        app.MapFallbackToFile(ClientRoutes, "index.html").AllowAnonymous();
    }
}
