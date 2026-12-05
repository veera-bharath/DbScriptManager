using DbScriptManager.Domain.Common;

namespace DbScriptManager.Application.Common.Interface;

public interface IUnitOfWork
{
    IRepository<T> GetRepository<T>() where T : class;

    /// <summary>
    /// Fails with a conflict right away when the loaded row is newer than the caller's copy,
    /// and makes the next save fail if someone else changes the row in between.
    /// </summary>
    void ExpectVersion(AuditableWithBaseEntity entity, byte[] expectedRowVersion);

    Task<int> SaveAsync(CancellationToken cancellationToken = default);
}
