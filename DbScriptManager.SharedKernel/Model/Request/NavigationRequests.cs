using System.ComponentModel.DataAnnotations;
using DbScriptManager.SharedKernel.Attributes;

namespace DbScriptManager.SharedKernel.Model.Request;

/// <summary>"Project", "Project/Release", "Project/Release/Database" or "Project/Release/Database/Script".</summary>
public class ContentPathRequest
{
    public const int MaxLength = 900;

    [RequiredText(MaxLength)]
    public string Path { get; init; } = string.Empty;
}

public class SearchScriptsRequest
{
    public const int MaxResultsLimit = 100;

    /// <summary>Text to find in script names, descriptions and SQL.</summary>
    [RequiredText(200)]
    public string Query { get; init; } = string.Empty;

    /// <summary>Limit the search to one project.</summary>
    public Guid? ProjectId { get; init; }

    [Range(1, MaxResultsLimit)]
    public int MaxResults { get; init; } = 25;
}
