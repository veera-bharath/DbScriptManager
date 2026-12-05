using System.Reflection;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace DbScriptManager.Api.Class;

/// <summary>
/// Marks every non-nullable property as required in the Swagger document, so generated
/// client types (Angular) don't make every field optional.
/// </summary>
public sealed class RequiredUnlessNullableSchemaFilter : ISchemaFilter
{
    public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
    {
        if (schema is not OpenApiSchema { Properties: not null } concrete)
        {
            return;
        }

        concrete.Required ??= new HashSet<string>();
        foreach (var (name, property) in concrete.Properties)
        {
            if (!IsNullable(property) && !IsNullableValueType(context.Type, name))
            {
                concrete.Required.Add(name);
            }
        }
    }

    private static bool IsNullable(IOpenApiSchema property) =>
        property.Type is { } type && type.HasFlag(JsonSchemaType.Null);

    /// <summary>
    /// Nullable enums (e.g. <c>AuditAction?</c>) are emitted as a reference to the enum schema, which
    /// carries no null marker, so they're recognised from the CLR property instead.
    /// </summary>
    private static bool IsNullableValueType(Type type, string jsonName)
    {
        var clrProperty = type.GetProperty(jsonName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        return clrProperty is not null && Nullable.GetUnderlyingType(clrProperty.PropertyType) is not null;
    }
}
