using DbScriptManager.Application.Common.Class;
using DbScriptManager.Domain.Common;
using DbScriptManager.Domain.Entities;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Application.Profiles;

/// <summary>Entity → response mappings, written as plain code (no mapping library).</summary>
public static class MappingProfile
{
    public static AuditInfoResponse ToAuditInfo(this AuditableWithBaseEntity entity) => new()
    {
        Created = entity.Created,
        CreatedBy = entity.CreatedBy,
        Modified = entity.Modified,
        ModifiedBy = entity.ModifiedBy,
        Version = VersionToken.Encode(entity.RowVersion)
    };

    public static ProjectAccessResponse ToResponse(this ProjectAccess access) => new()
    {
        CanCreate = access.HasFlag(ProjectAccess.Create),
        CanRead = access.HasFlag(ProjectAccess.Read),
        CanUpdate = access.HasFlag(ProjectAccess.Update),
        CanDelete = access.HasFlag(ProjectAccess.Delete)
    };

    public static ProjectAccess ToAccess(this ProjectPermissionRequest request) =>
        (request.CanCreate ? ProjectAccess.Create : ProjectAccess.None)
        | (request.CanRead ? ProjectAccess.Read : ProjectAccess.None)
        | (request.CanUpdate ? ProjectAccess.Update : ProjectAccess.None)
        | (request.CanDelete ? ProjectAccess.Delete : ProjectAccess.None);

    public static ProjectResponse ToResponse(this Project project, ProjectAccess access) => new()
    {
        Id = project.ID,
        Name = project.Name,
        Description = project.Description,
        Access = access.ToResponse(),
        Audit = project.ToAuditInfo()
    };

    /// <summary>Requires <see cref="Release.Project"/> to be loaded.</summary>
    public static ReleaseResponse ToResponse(this Release release, ProjectAccess access) => new()
    {
        Id = release.ID,
        ProjectId = release.ProjectID,
        ProjectName = release.Project.Name,
        Name = release.Name,
        Description = release.Description,
        Status = release.Status,
        CompletedAt = release.CompletedAt,
        CompletedBy = release.CompletedBy,
        Access = access.ToResponse(),
        Audit = release.ToAuditInfo()
    };

    /// <summary>Requires <see cref="TargetDatabase.Release"/> and its project to be loaded.</summary>
    public static DatabaseResponse ToResponse(this TargetDatabase database, ProjectAccess access) => new()
    {
        Id = database.ID,
        Name = database.Name,
        Description = database.Description,
        ReleaseId = database.ReleaseID,
        ReleaseName = database.Release.Name,
        ReleaseStatus = database.Release.Status,
        ProjectId = database.Release.ProjectID,
        ProjectName = database.Release.Project.Name,
        Access = access.ToResponse(),
        Audit = database.ToAuditInfo()
    };

    public static ScriptResponse ToResponse(this Script script) => new()
    {
        Id = script.ID,
        DatabaseId = script.TargetDatabaseID,
        Name = script.Name,
        Description = script.Description,
        Content = script.Content,
        SortOrder = script.SortOrder,
        Audit = script.ToAuditInfo()
    };

    public static ScriptRevisionDetailResponse ToResponse(this ScriptRevision revision) => new()
    {
        ScriptId = revision.ScriptID,
        RevisionNumber = revision.RevisionNumber,
        Name = revision.Name,
        Description = revision.Description,
        Content = revision.Content,
        ChangedBy = revision.ChangedBy,
        ChangedAt = revision.ChangedAt,
        ChangeSource = revision.ChangeSource,
        RestoredFromRevision = revision.RestoredFromRevision
    };

    public static AuditLogEntryResponse ToResponse(this AuditLog entry) => new()
    {
        Id = entry.ID,
        At = entry.At,
        Actor = entry.Actor,
        Source = entry.Source,
        Action = entry.Action,
        EntityType = entry.EntityType,
        EntityId = entry.EntityID,
        EntityName = entry.EntityName,
        Changed = AuditDetails.ChangedProperties(entry.Details)
    };

    public static UserResponse ToResponse(this User user, List<ProjectPermissionResponse> projectPermissions) => new()
    {
        Id = user.ID,
        UserName = user.UserName,
        DisplayName = user.DisplayName,
        Role = user.Role,
        IsActive = user.IsActive,
        MustChangePassword = user.MustChangePassword,
        LockoutEndsAt = user.LockoutEndsAt,
        ProjectPermissions = projectPermissions,
        Audit = user.ToAuditInfo()
    };

    public static ProjectPermissionResponse ToPermissionResponse(this Project project, ProjectAccess access) => new()
    {
        ProjectId = project.ID,
        ProjectName = project.Name,
        CanCreate = access.HasFlag(ProjectAccess.Create),
        CanRead = access.HasFlag(ProjectAccess.Read),
        CanUpdate = access.HasFlag(ProjectAccess.Update),
        CanDelete = access.HasFlag(ProjectAccess.Delete)
    };

    public static UserProfileResponse ToProfile(this User user) => new()
    {
        Id = user.ID,
        UserName = user.UserName,
        DisplayName = user.DisplayName,
        Role = user.Role,
        MustChangePassword = user.MustChangePassword
    };
}
