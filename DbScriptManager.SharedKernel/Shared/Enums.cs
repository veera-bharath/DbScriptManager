namespace DbScriptManager.SharedKernel.Shared;

public enum ReleaseStatus
{
    /// <summary>Scripts can be added, edited, reordered and deleted.</summary>
    Draft,

    /// <summary>Release is done; its databases and scripts are frozen.</summary>
    Completed
}

/// <summary>Each role includes all permissions of the roles before it.</summary>
public enum UserRole
{
    /// <summary>Reads and writes content in Draft releases.</summary>
    User,

    /// <summary>Also completes and reopens releases.</summary>
    ReleaseManager,

    /// <summary>Also manages users and imports backups.</summary>
    Admin
}

/// <summary>Which client made a change: the web UI, a direct API caller, an LLM via MCP, or the app itself.</summary>
public enum ChangeSource
{
    Api,
    Ui,
    Mcp,
    System
}

/// <summary>
/// What a user may do inside one project (its releases, databases and scripts). Admins may do everything everywhere.
/// Create, Update and Delete each imply Read: a project without Read is invisible to the user.
/// </summary>
[Flags]
public enum ProjectAccess
{
    None = 0,
    Create = 1,
    Read = 2,
    Update = 4,
    Delete = 8,
    Full = Create | Read | Update | Delete
}

public enum AuditAction
{
    Created,
    Updated,
    Deleted
}
