namespace DbScriptManager.Domain.Exception;

public abstract class DomainException(string message) : System.Exception(message);

public class DomainNotFoundException(string entityName, Guid id)
    : DomainException($"{entityName} '{id}' was not found.");

/// <summary>The request is malformed or breaks a validation rule. <see cref="Errors"/> lists problems per field.</summary>
public class DomainBadRequestsException(string message, IReadOnlyDictionary<string, string[]>? errors = null)
    : DomainException(message)
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors ?? new Dictionary<string, string[]>();

    public static DomainBadRequestsException ForField(string field, string message) =>
        new(message, new Dictionary<string, string[]> { [field] = [message] });
}

/// <summary>The request clashes with the current state (duplicate name, stale version, completed release).</summary>
public class DomainConflictException(string message) : DomainException(message);

public class DomainUnauthorizedException(string message) : DomainException(message);

/// <summary>The caller is known but lacks the permission for this action (HTTP 403).</summary>
public class DomainForbiddenException(string message) : DomainException(message);

public class ReleaseCompletedException(string releaseName)
    : DomainConflictException($"Release '{releaseName}' is completed and can no longer be changed. Reopen it first.");
