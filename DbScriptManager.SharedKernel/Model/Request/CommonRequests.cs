using DbScriptManager.SharedKernel.Attributes;

namespace DbScriptManager.SharedKernel.Model.Request;

/// <summary>Identifies one item, or the parent whose children are requested.</summary>
public class IdRequest
{
    [NotEmptyGuid]
    public Guid Id { get; init; }
}

public class SearchRequest
{
    public string? Search { get; init; }
}
