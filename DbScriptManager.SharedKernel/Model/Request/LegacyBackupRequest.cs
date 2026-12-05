using System.ComponentModel.DataAnnotations;

namespace DbScriptManager.SharedKernel.Model.Request;

/// <summary>JSON backup produced by the original browser app ("Backup &amp; Restore" → export).</summary>
public class LegacyBackupRequest
{
    public int Version { get; init; }

    [Required(ErrorMessage = "This is not a DbScriptManager backup file.")]
    public LegacyBackupData? Data { get; init; }
}

public class LegacyBackupData
{
    public IReadOnlyList<LegacyProject> Projects { get; init; } = [];
    public IReadOnlyList<LegacyRelease> Releases { get; init; } = [];
    public IReadOnlyList<LegacyDatabase> Databases { get; init; } = [];
    public IReadOnlyList<LegacyScript> Scripts { get; init; } = [];
}

public class LegacyProject
{
    public string Id { get; init; } = string.Empty;
    public string? Name { get; init; }
    public string? Description { get; init; }
}

public class LegacyRelease
{
    public string Id { get; init; } = string.Empty;
    public string ProjectId { get; init; } = string.Empty;
    public string? Name { get; init; }
    public string? Description { get; init; }
}

public class LegacyDatabase
{
    public string Id { get; init; } = string.Empty;
    public string ReleaseId { get; init; } = string.Empty;
    public string? Name { get; init; }
    public string? Description { get; init; }
}

public class LegacyScript
{
    public string Id { get; init; } = string.Empty;
    public string DbId { get; init; } = string.Empty;
    public string? Name { get; init; }
    public string? Description { get; init; }
    public string? Content { get; init; }
    public int? Order { get; init; }
}
