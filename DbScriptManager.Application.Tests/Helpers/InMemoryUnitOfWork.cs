using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Domain.Common;
using DbScriptManager.Domain.Exception;

namespace DbScriptManager.Application.Tests.Helpers;

/// <summary>
/// <see cref="IUnitOfWork"/> over in-memory lists. Like the real one, soft-deleted rows are hidden
/// and a stale version is rejected. <see cref="SaveCount"/> shows whether changes were saved.
/// </summary>
public sealed class InMemoryUnitOfWork : IUnitOfWork
{
    private readonly Dictionary<Type, object> _repositories = new();

    public int SaveCount { get; private set; }

    public IRepository<T> GetRepository<T>() where T : class => Repository<T>();

    public InMemoryRepository<T> Repository<T>() where T : class
    {
        if (!_repositories.TryGetValue(typeof(T), out var repository))
        {
            repository = new InMemoryRepository<T>();
            _repositories[typeof(T)] = repository;
        }

        return (InMemoryRepository<T>)repository;
    }

    public void ExpectVersion(AuditableWithBaseEntity entity, byte[] expectedRowVersion)
    {
        if (!entity.RowVersion.SequenceEqual(expectedRowVersion))
        {
            throw new DomainConflictException("stale version");
        }
    }

    public Task<int> SaveAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.FromResult(1);
    }
}

public sealed class InMemoryRepository<T> : IRepository<T> where T : class
{
    public List<T> Items { get; } = [];

    public IQueryable<T> Table => Visible().AsAsyncQueryable();

    public IQueryable<T> TableNoTracking => Table;

    public void Add(T entity) => Items.Add(entity);

    private IEnumerable<T> Visible() => Items.Where(item => item is not IAuditableEntity { IsDeleted: true });
}
