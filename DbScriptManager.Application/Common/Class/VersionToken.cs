using DbScriptManager.Domain.Exception;

namespace DbScriptManager.Application.Common.Class;

/// <summary>Converts a row version to and from the opaque string clients send back on updates.</summary>
public static class VersionToken
{
    private const string FieldName = "Version";

    public static string Encode(byte[] rowVersion) => Convert.ToBase64String(rowVersion);

    public static byte[] Decode(string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
        {
            throw DomainBadRequestsException.ForField(FieldName, $"{FieldName} is required.");
        }

        try
        {
            return Convert.FromBase64String(version);
        }
        catch (FormatException)
        {
            throw DomainBadRequestsException.ForField(FieldName, $"{FieldName} is not a valid version token.");
        }
    }
}
