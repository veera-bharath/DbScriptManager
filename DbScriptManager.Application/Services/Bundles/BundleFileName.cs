using System.Text.RegularExpressions;

namespace DbScriptManager.Application.Services.Bundles;

/// <summary>Builds "&lt;project&gt; &lt;release&gt; &lt;database&gt; &lt;environment&gt;.sql", skipping empty parts.</summary>
public static partial class BundleFileName
{
    private const string FallbackName = "scripts";

    public static string Create(params string?[] parts)
    {
        var cleanParts = parts
            .Where(part => !string.IsNullOrWhiteSpace(part))
            .Select(part => InvalidFileNameCharacters().Replace(part!.Trim(), "_"));

        var name = string.Join(' ', cleanParts);
        return $"{(name.Length == 0 ? FallbackName : name)}.sql";
    }

    [GeneratedRegex("""[/\\?%*:|"<>]""")]
    private static partial Regex InvalidFileNameCharacters();
}
