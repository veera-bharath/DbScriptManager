using DbScriptManager.Domain.Common;

namespace DbScriptManager.Domain.Entities;

public class Project : AuditableWithBaseEntity, INamedEntity
{
    public const int NameMaxLength = FieldLimits.Name;
    public const int DescriptionMaxLength = FieldLimits.Description;

    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public List<Release> Releases { get; } = [];
}
