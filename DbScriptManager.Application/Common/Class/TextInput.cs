namespace DbScriptManager.Application.Common.Class;

internal static class TextInput
{
    /// <summary>Trimmed text, or empty when missing.</summary>
    public static string Clean(string? value) => value?.Trim() ?? string.Empty;
}
