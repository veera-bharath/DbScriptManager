using System.Collections.Concurrent;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Domain.Common;
using DbScriptManager.Domain.Constants;
using DbScriptManager.Domain.Exception;

namespace DbScriptManager.Infrastructure.Persistence.Configuration;

internal sealed class UnitOfWork(ApplicationDBContext context) : IUnitOfWork
{
    private readonly ConcurrentDictionary<Type, object> _repositories = new();

    public IRepository<T> GetRepository<T>() where T : class =>
        (IRepository<T>)_repositories.GetOrAdd(typeof(T), _ => new EFRepository<T>(context));

    public void ExpectVersion(AuditableWithBaseEntity entity, byte[] expectedRowVersion)
    {
        if (!entity.RowVersion.AsSpan().SequenceEqual(expectedRowVersion))
        {
            throw new DomainConflictException(GeneralConstants.ConcurrencyConflict);
        }

        context.Entry(entity).Property(e => e.RowVersion).OriginalValue = expectedRowVersion;
    }

    public Task<int> SaveAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);
}
