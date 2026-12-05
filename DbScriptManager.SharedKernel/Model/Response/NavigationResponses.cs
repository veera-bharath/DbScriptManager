using DbScriptManager.SharedKernel.Shared;

namespace DbScriptManager.SharedKernel.Model.Response;

/// <summary>
/// Ids for a "Project/Release/Database/Script" path. Parts beyond what the path named are null.
/// </summary>
public class ContentPathResponse
{
    public Guid ProjectId { get; init; }
    public string ProjectName { get; init; } = string.Empty;
    public Guid? ReleaseId { get; init; }
    public string? ReleaseName { get; init; }
    public ReleaseStatus? ReleaseStatus { get; init; }
    public Guid? DatabaseId { get; init; }
    public string? DatabaseName { get; init; }
    public Guid? ScriptId { get; init; }
    public string? ScriptName { get; init; }
}

/// <summary>A script that matched a search, with where it lives.</summary>
public class ScriptSearchResultResponse
{
    public Guid ScriptId { get; init; }
    public string ScriptName { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int SortOrder { get; init; }
    public Guid DatabaseId { get; init; }
    public string DatabaseName { get; init; } = string.Empty;
    public Guid ReleaseId { get; init; }
    public string ReleaseName { get; init; } = string.Empty;
    public ReleaseStatus ReleaseStatus { get; init; }
    public Guid ProjectId { get; init; }
    public string ProjectName { get; init; } = string.Empty;
}

/// <summary>One saved version of a script (without its SQL).</summary>
public class ScriptRevisionResponse
{
    public int RevisionNumber { get; init; }
    public string Name { get; init; } = string.Empty;
    public string ChangedBy { get; init; } = string.Empty;
    public DateTime ChangedAt { get; init; }
    public ChangeSource ChangeSource { get; init; }

    /// <summary>Set when this version was made by restoring an older one.</summary>
    public int? RestoredFromRevision { get; init; }
}
