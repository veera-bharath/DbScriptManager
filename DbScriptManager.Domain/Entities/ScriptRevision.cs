using DbScriptManager.Domain.Common;

namespace DbScriptManager.Domain.Entities;

/// <summary>Immutable snapshot of a script, taken every time it is created or changed.</summary>
public class ScriptRevision : BaseEntity
{
    public Guid ScriptID { get; init; }
    public int RevisionNumber { get; init; }

    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;

    public string ChangedBy { get; init; } = string.Empty;
    public DateTime ChangedAt { get; init; }
    public ChangeSource ChangeSource { get; init; }

    /// <summary>Set when this version was made by restoring an older one.</summary>
    public int? RestoredFromRevision { get; init; }
}
