namespace DbScriptManager.Application.Common.Interface;

public interface IRepository<T> where T : class
{
    /// <summary>Tracked query: entities loaded here are saved by <see cref="IUnitOfWork.SaveAsync"/>.</summary>
    IQueryable<T> Table { get; }

    /// <summary>Untracked query for read-only use.</summary>
    IQueryable<T> TableNoTracking { get; }

    void Add(T entity);
}
