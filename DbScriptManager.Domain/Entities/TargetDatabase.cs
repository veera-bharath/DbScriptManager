using DbScriptManager.Domain.Common;

namespace DbScriptManager.Domain.Entities;

/// <summary>
/// A database that a release's scripts are meant for (e.g. AuthDB).
/// Only a label: this application never connects to it.
/// </summary>
public class TargetDatabase : AuditableWithBaseEntity, INamedEntity
{
    public const int NameMaxLength = FieldLimits.Name;
    public const int DescriptionMaxLength = FieldLimits.Description;

    public Guid ReleaseID { get; set; }
    public Release Release { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public List<Script> Scripts { get; } = [];
}
