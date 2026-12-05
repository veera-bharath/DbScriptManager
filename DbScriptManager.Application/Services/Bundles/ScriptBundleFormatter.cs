namespace DbScriptManager.Application.Services.Bundles;

public sealed record BundleItem(string Name, string Content);

/// <summary>
/// Joins scripts into one file using the team's standard delimiters
/// (same output as the original browser app):
/// <code>
/// ------------------------
/// 1. name - Start
/// ------------------------
///
/// script...
///
/// ------------------------
/// name - End
/// ------------------------
/// </code>
/// </summary>
public static class ScriptBundleFormatter
{
    private const string Divider = "------------------------";
    private const string ScriptSeparator = "\n\n\n";

    public static string Format(IEnumerable<BundleItem> orderedScripts) =>
        string.Join(ScriptSeparator, orderedScripts.Select((script, index) => FormatOne(script, index + 1)));

    private static string FormatOne(BundleItem script, int orderNumber)
    {
        var name = string.IsNullOrWhiteSpace(script.Name) ? "Untitled Script" : script.Name;
        var content = script.Content.Trim();

        return $"{Divider}\n{orderNumber}. {name} - Start\n{Divider}\n\n{content}\n\n{Divider}\n{name} - End\n{Divider}";
    }
}
