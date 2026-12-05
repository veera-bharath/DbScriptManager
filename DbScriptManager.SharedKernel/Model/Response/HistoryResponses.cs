using DbScriptManager.SharedKernel.Shared;

namespace DbScriptManager.SharedKernel.Model.Response;

/// <summary>One saved version of a script, with its SQL.</summary>
public class ScriptRevisionDetailResponse : ScriptRevisionResponse
{
    public Guid ScriptId { get; init; }
    public string Description { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
}

/// <summary>One change to a project, release, database, script or user.</summary>
public class AuditLogEntryResponse
{
    public Guid Id { get; init; }
    public DateTime At { get; init; }
    public string Actor { get; init; } = string.Empty;
    public ChangeSource Source { get; init; }
    public AuditAction Action { get; init; }
    public string EntityType { get; init; } = string.Empty;
    public Guid EntityId { get; init; }

    /// <summary>The item's name when the change was made (empty for entries written before names were recorded).</summary>
    public string EntityName { get; init; } = string.Empty;

    /// <summary>Names of the changed fields, for updates.</summary>
    public List<string> Changed { get; init; } = [];
}

public class AuditLogPageResponse
{
    public List<AuditLogEntryResponse> Items { get; init; } = [];
    public int TotalCount { get; init; }
}
