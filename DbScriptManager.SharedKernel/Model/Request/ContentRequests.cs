using System.ComponentModel.DataAnnotations;
using DbScriptManager.SharedKernel.Attributes;
using DbScriptManager.SharedKernel.Shared;

namespace DbScriptManager.SharedKernel.Model.Request;

public class CreateProjectRequest
{
    [RequiredText(FieldLimits.Name)]
    public string Name { get; init; } = string.Empty;

    [StringLength(FieldLimits.Description)]
    public string? Description { get; init; }
}

public class UpdateProjectRequest : CreateProjectRequest
{
    [NotEmptyGuid]
    public Guid Id { get; init; }

    /// <summary>The <c>audit.version</c> last read; a stale value is rejected with 409.</summary>
    [Required]
    public string Version { get; init; } = string.Empty;
}

public class CreateReleaseRequest
{
    [NotEmptyGuid]
    public Guid ProjectId { get; init; }

    [RequiredText(FieldLimits.Name)]
    public string Name { get; init; } = string.Empty;

    [StringLength(FieldLimits.Description)]
    public string? Description { get; init; }
}

public class UpdateReleaseRequest
{
    [NotEmptyGuid]
    public Guid Id { get; init; }

    [RequiredText(FieldLimits.Name)]
    public string Name { get; init; } = string.Empty;

    [StringLength(FieldLimits.Description)]
    public string? Description { get; init; }

    [Required]
    public string Version { get; init; } = string.Empty;
}

public class CreateDatabaseRequest
{
    [NotEmptyGuid]
    public Guid ReleaseId { get; init; }

    [RequiredText(FieldLimits.Name)]
    public string Name { get; init; } = string.Empty;

    [StringLength(FieldLimits.Description)]
    public string? Description { get; init; }
}

public class UpdateDatabaseRequest
{
    [NotEmptyGuid]
    public Guid Id { get; init; }

    [RequiredText(FieldLimits.Name)]
    public string Name { get; init; } = string.Empty;

    [StringLength(FieldLimits.Description)]
    public string? Description { get; init; }

    [Required]
    public string Version { get; init; } = string.Empty;
}

public class CreateScriptRequest
{
    [NotEmptyGuid]
    public Guid DatabaseId { get; init; }

    [RequiredText(FieldLimits.Name)]
    public string Name { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string Content { get; init; } = string.Empty;

    [StringLength(FieldLimits.Description)]
    public string? Description { get; init; }

    /// <summary>1-based place in the execution order; appended at the end when omitted.</summary>
    [Range(1, int.MaxValue)]
    public int? Position { get; init; }
}

public class UpdateScriptRequest
{
    [NotEmptyGuid]
    public Guid Id { get; init; }

    [RequiredText(FieldLimits.Name)]
    public string Name { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string Content { get; init; } = string.Empty;

    [StringLength(FieldLimits.Description)]
    public string? Description { get; init; }

    [Required]
    public string Version { get; init; } = string.Empty;
}

/// <summary>New execution order; must list every script of the database exactly once.</summary>
public class ReorderScriptsRequest
{
    [NotEmptyGuid]
    public Guid DatabaseId { get; init; }

    [Required]
    public IReadOnlyList<Guid> ScriptIds { get; init; } = [];
}

public class BundleRequest
{
    [NotEmptyGuid]
    public Guid DatabaseId { get; init; }

    /// <summary>Optional label such as DEV, QA or PROD, added to the file name.</summary>
    [StringLength(FieldLimits.Environment)]
    public string? Environment { get; init; }
}
