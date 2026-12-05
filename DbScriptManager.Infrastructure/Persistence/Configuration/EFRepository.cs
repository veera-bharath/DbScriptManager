using DbScriptManager.Application.Common.Interface;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Infrastructure.Persistence.Configuration;

internal sealed class EFRepository<T>(ApplicationDBContext context) : IRepository<T> where T : class
{
    public IQueryable<T> Table => context.Set<T>();

    public IQueryable<T> TableNoTracking => context.Set<T>().AsNoTracking();

    public void Add(T entity) => context.Set<T>().Add(entity);
}
