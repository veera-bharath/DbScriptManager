namespace DbScriptManager.Domain.Common;

/// <summary>
/// Entity that records who created and last changed it, and is hidden instead of physically removed.
/// The persistence layer fills these columns; services never set them.
/// </summary>
public interface IAuditableEntity
{
    bool IsDeleted { get; set; }
    DateTime Created { get; set; }

    /// <summary>User name of the creator; "system" for changes made by the app itself.</summary>
    string CreatedBy { get; set; }

    DateTime Modified { get; set; }
    string ModifiedBy { get; set; }
}
