namespace DbScriptManager.Domain.Common;

public abstract class AuditableWithBaseEntity : BaseEntity, IAuditableEntity
{
    public bool IsDeleted { get; set; }
    public DateTime Created { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime Modified { get; set; }
    public string ModifiedBy { get; set; } = string.Empty;

    /// <summary>Optimistic concurrency token (SQL Server rowversion).</summary>
    public byte[] RowVersion { get; set; } = [];
}
