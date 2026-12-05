using System.Text.Json;

namespace DbScriptManager.Application.Common.Class;

/// <summary>
/// The JSON stored in <c>AuditLog.Details</c>: <c>{"changed":["Name","Content"]}</c>.
/// Holds property names only, never values, so the log can't leak script text or password hashes.
/// </summary>
public static class AuditDetails
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static string Serialize(IReadOnlyList<string> changedProperties) =>
        JsonSerializer.Serialize(new Payload(changedProperties.ToList()), Json);

    /// <summary>The changed property names, or an empty list when the details can't be read.</summary>
    public static List<string> ChangedProperties(string details)
    {
        try
        {
            return JsonSerializer.Deserialize<Payload>(details, Json)?.Changed ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private sealed record Payload(List<string>? Changed);
}
