using DbScriptManager.SharedKernel.Shared;

namespace DbScriptManager.SharedKernel.Model.Response;

/// <summary>Who created and last changed an item, plus the version to send back on update.</summary>
public class AuditInfoResponse
{
    public DateTime Created { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public DateTime Modified { get; init; }
    public string ModifiedBy { get; init; } = string.Empty;
    public string Version { get; init; } = string.Empty;
}

/// <summary>What the signed-in user may do in a project; the UI shows only the actions allowed.</summary>
public class ProjectAccessResponse
{
    public bool CanCreate { get; init; }
    public bool CanRead { get; init; }
    public bool CanUpdate { get; init; }
    public bool CanDelete { get; init; }
}

public class ProjectSummaryResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int ReleaseCount { get; init; }
    public DateTime Modified { get; init; }
    public ProjectAccessResponse Access { get; init; } = new();
}

public class ProjectResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public ProjectAccessResponse Access { get; init; } = new();
    public AuditInfoResponse Audit { get; init; } = new();
}

public class ReleaseSummaryResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public ReleaseStatus Status { get; init; }
    public int DatabaseCount { get; init; }
    public DateTime? CompletedAt { get; init; }
    public string? CompletedBy { get; init; }
    public DateTime Modified { get; init; }
}

public class ReleaseResponse
{
    public Guid Id { get; init; }
    public Guid ProjectId { get; init; }
    public string ProjectName { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public ReleaseStatus Status { get; init; }
    public DateTime? CompletedAt { get; init; }
    public string? CompletedBy { get; init; }

    /// <summary>The signed-in user's rights in the release's project.</summary>
    public ProjectAccessResponse Access { get; init; } = new();

    public AuditInfoResponse Audit { get; init; } = new();
}

public class DatabaseSummaryResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int ScriptCount { get; init; }
    public DateTime Modified { get; init; }
}

public class DatabaseResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public Guid ReleaseId { get; init; }
    public string ReleaseName { get; init; } = string.Empty;
    public ReleaseStatus ReleaseStatus { get; init; }
    public Guid ProjectId { get; init; }
    public string ProjectName { get; init; } = string.Empty;

    /// <summary>The signed-in user's rights in the database's project.</summary>
    public ProjectAccessResponse Access { get; init; } = new();

    public AuditInfoResponse Audit { get; init; } = new();
}

/// <summary>Script without its SQL, for lists.</summary>
public class ScriptSummaryResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int SortOrder { get; init; }
    public DateTime Modified { get; init; }
    public string ModifiedBy { get; init; } = string.Empty;
}

public class ScriptResponse
{
    public Guid Id { get; init; }
    public Guid DatabaseId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public int SortOrder { get; init; }
    public AuditInfoResponse Audit { get; init; } = new();
}

/// <summary>All scripts of a database joined into one deployable file.</summary>
public class BundleResponse
{
    public string FileName { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
}

public class ImportResultResponse
{
    public int Projects { get; init; }
    public int Releases { get; init; }
    public int Databases { get; init; }
    public int Scripts { get; init; }

    /// <summary>Projects not imported because a project with that name already exists.</summary>
    public IReadOnlyList<string> SkippedProjects { get; init; } = [];
}
