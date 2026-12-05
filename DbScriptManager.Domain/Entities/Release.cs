using DbScriptManager.Domain.Common;
using DbScriptManager.Domain.Exception;

namespace DbScriptManager.Domain.Entities;

public class Release : AuditableWithBaseEntity, INamedEntity
{
    public const int NameMaxLength = FieldLimits.Name;
    public const int DescriptionMaxLength = FieldLimits.Description;

    public Guid ProjectID { get; set; }
    public Project Project { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public ReleaseStatus Status { get; private set; } = ReleaseStatus.Draft;
    public DateTime? CompletedAt { get; private set; }
    public string? CompletedBy { get; private set; }

    public List<TargetDatabase> Databases { get; } = [];

    public bool IsCompleted => Status == ReleaseStatus.Completed;

    /// <summary>Throws when the release, or anything inside it, may not be changed.</summary>
    public void EnsureEditable()
    {
        if (IsCompleted)
        {
            throw new ReleaseCompletedException(Name);
        }
    }

    public void Complete(string completedBy, DateTime completedAt)
    {
        EnsureEditable();
        Status = ReleaseStatus.Completed;
        CompletedBy = completedBy;
        CompletedAt = completedAt;
    }

    public void Reopen()
    {
        if (!IsCompleted)
        {
            throw new DomainConflictException($"Release '{Name}' is not completed.");
        }

        Status = ReleaseStatus.Draft;
        CompletedBy = null;
        CompletedAt = null;
    }
}
