using System.ComponentModel.DataAnnotations;
using DbScriptManager.SharedKernel.Attributes;
using DbScriptManager.SharedKernel.Shared;

namespace DbScriptManager.SharedKernel.Model.Request;

/// <summary>One saved version of a script.</summary>
public class ScriptRevisionRequest
{
    [NotEmptyGuid]
    public Guid ScriptId { get; init; }

    [Range(1, int.MaxValue)]
    public int RevisionNumber { get; init; }
}

/// <summary>Makes a saved version the script's current content again (recorded as a new version).</summary>
public class RestoreScriptRevisionRequest : ScriptRevisionRequest
{
    /// <summary>The script's <c>audit.version</c> as last read; a stale value is rejected.</summary>
    [Required]
    public string Version { get; init; } = string.Empty;
}

/// <summary>Filters for the audit log. All filters are optional; newest entries come first.</summary>
public class AuditLogRequest
{
    public const int MaxPageSize = 200;

    /// <summary>Part of the user name or of the item's name.</summary>
    [StringLength(FieldLimits.Name)]
    public string? Search { get; init; }

    /// <summary>Project, Release, TargetDatabase, Script or User.</summary>
    [StringLength(FieldLimits.Name)]
    public string? EntityType { get; init; }

    public AuditAction? Action { get; init; }

    public ChangeSource? Source { get; init; }

    public DateTime? From { get; init; }

    /// <summary>Exclusive upper bound.</summary>
    public DateTime? To { get; init; }

    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    [Range(1, MaxPageSize)]
    public int PageSize { get; init; } = 50;
}
