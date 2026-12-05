using DbScriptManager.Domain.Common;

namespace DbScriptManager.Domain.Entities;

/// <summary>Append-only record of a change to any audited entity.</summary>
public class AuditLog : BaseEntity
{
    public string EntityType { get; init; } = string.Empty;
    public Guid EntityID { get; init; }

    /// <summary>The item's name (or user name) at the time of the change, so the log stays readable after renames and deletes.</summary>
    public string EntityName { get; init; } = string.Empty;
    public AuditAction Action { get; init; }
    public string Actor { get; init; } = string.Empty;
    public ChangeSource Source { get; init; }
    public DateTime At { get; init; }

    /// <summary>JSON with the names of the changed properties (never their values).</summary>
    public string Details { get; init; } = string.Empty;
}
