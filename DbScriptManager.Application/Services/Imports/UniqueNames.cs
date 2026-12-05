namespace DbScriptManager.Application.Services.Imports;

/// <summary>
/// Hands out names that are unique within one scope (case-insensitive, like SQL Server's default collation),
/// cut to the column length. Clashes get a " (2)", " (3)"… suffix.
/// </summary>
internal sealed class UniqueNames(int maxLength)
{
    private readonly HashSet<string> _used = new(StringComparer.OrdinalIgnoreCase);

    public string Claim(string? requested)
    {
        var baseName = Truncate(string.IsNullOrWhiteSpace(requested) ? "Untitled" : requested.Trim(), maxLength);
        var name = baseName;
        for (var copy = 2; !_used.Add(name); copy++)
        {
            var suffix = $" ({copy})";
            name = Truncate(baseName, maxLength - suffix.Length) + suffix;
        }

        return name;
    }

    private static string Truncate(string value, int length) => value.Length <= length ? value : value[..length];
}
