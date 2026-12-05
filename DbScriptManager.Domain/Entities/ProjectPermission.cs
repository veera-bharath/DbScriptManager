using DbScriptManager.Domain.Common;

namespace DbScriptManager.Domain.Entities;

/// <summary>
/// One user's rights in one project. Rows are never deleted: taking access away clears the rights,
/// so every grant and removal stays in the audit log.
/// </summary>
public class ProjectPermission : AuditableWithBaseEntity, INamedEntity
{
    public Guid UserID { get; set; }
    public User? User { get; set; }

    public Guid ProjectID { get; set; }
    public Project? Project { get; set; }

    public bool CanCreate { get; private set; }
    public bool CanRead { get; private set; }
    public bool CanUpdate { get; private set; }
    public bool CanDelete { get; private set; }

    /// <summary>Shown in the audit log as "user / project".</summary>
    string INamedEntity.Name => $"{User?.UserName} / {Project?.Name}";

    public ProjectAccess Access =>
        (CanCreate ? ProjectAccess.Create : ProjectAccess.None)
        | (CanRead ? ProjectAccess.Read : ProjectAccess.None)
        | (CanUpdate ? ProjectAccess.Update : ProjectAccess.None)
        | (CanDelete ? ProjectAccess.Delete : ProjectAccess.None);

    /// <summary>Replaces the rights. Any right to change something includes the right to see it.</summary>
    public void SetAccess(ProjectAccess access)
    {
        var effective = WithImpliedRead(access);
        CanCreate = effective.HasFlag(ProjectAccess.Create);
        CanRead = effective.HasFlag(ProjectAccess.Read);
        CanUpdate = effective.HasFlag(ProjectAccess.Update);
        CanDelete = effective.HasFlag(ProjectAccess.Delete);
    }

    public static ProjectAccess WithImpliedRead(ProjectAccess access) =>
        access == ProjectAccess.None ? access : access | ProjectAccess.Read;
}
