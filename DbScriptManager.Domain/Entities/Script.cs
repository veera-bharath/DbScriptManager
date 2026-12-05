using DbScriptManager.Domain.Common;

namespace DbScriptManager.Domain.Entities;

public class Script : AuditableWithBaseEntity, INamedEntity
{
    public const int NameMaxLength = FieldLimits.Name;
    public const int DescriptionMaxLength = FieldLimits.Description;

    public Guid TargetDatabaseID { get; set; }
    public TargetDatabase TargetDatabase { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;

    /// <summary>1-based execution order within the target database.</summary>
    public int SortOrder { get; set; }
}
