using System.Reflection;
using DbScriptManager.Api.Class;
using Microsoft.OpenApi;

namespace DbScriptManager.Api.Registrations;

public class SwaggerRegistration : IWebApplicationBuilderRegistration
{
    public const string DocumentName = "v1";
    private const string BearerScheme = "Bearer";

    public void RegisterServices(WebApplicationBuilder builder)
    {
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc(DocumentName, new OpenApiInfo { Title = "DbScriptManager API", Version = DocumentName });
            options.SupportNonNullableReferenceTypes();
            options.SchemaFilter<RequiredUnlessNullableSchemaFilter>();
            options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml"));

            options.AddSecurityDefinition(BearerScheme, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Access token from Auth/Login."
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(BearerScheme, document)] = []
            });
        });
    }
}

/// <summary>
/// Development-only Swagger UI and document. Called by <see cref="MvcWebAppRegistration"/> so it sits
/// before authorization in the pipeline; otherwise the sign-in-by-default policy would block it.
/// </summary>
internal static class SwaggerPipeline
{
    public static void UseSwaggerInDevelopment(this WebApplication app, IWebHostEnvironment env)
    {
        if (!env.IsDevelopment())
        {
            return;
        }

        app.UseSwaggerUI(options =>
            options.SwaggerEndpoint($"/swagger/{SwaggerRegistration.DocumentName}/swagger.json", "DbScriptManager API v1"));
        app.MapSwagger().AllowAnonymous();
    }
}
