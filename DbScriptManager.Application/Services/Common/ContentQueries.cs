using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Domain.Entities;
using DbScriptManager.Domain.Exception;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Application.Services.Common;

/// <summary>
/// Loads a content item (tracked) together with the parents its rules depend on,
/// or throws <see cref="DomainNotFoundException"/>.
/// </summary>
internal static class ContentQueries
{
    public static async Task<Project> GetProjectAsync(this IUnitOfWork unitOfWork, Guid id, CancellationToken ct) =>
        await unitOfWork.GetRepository<Project>().Table.FirstOrDefaultAsync(p => p.ID == id, ct)
        ?? throw new DomainNotFoundException("Project", id);

    public static async Task<Release> GetReleaseAsync(this IUnitOfWork unitOfWork, Guid id, CancellationToken ct) =>
        await unitOfWork.GetRepository<Release>().Table
            .Include(r => r.Project)
            .FirstOrDefaultAsync(r => r.ID == id, ct)
        ?? throw new DomainNotFoundException("Release", id);

    public static async Task<TargetDatabase> GetDatabaseAsync(this IUnitOfWork unitOfWork, Guid id, CancellationToken ct) =>
        await unitOfWork.GetRepository<TargetDatabase>().Table
            .Include(d => d.Release).ThenInclude(r => r.Project)
            .FirstOrDefaultAsync(d => d.ID == id, ct)
        ?? throw new DomainNotFoundException("Database", id);

    public static async Task<Script> GetScriptAsync(this IUnitOfWork unitOfWork, Guid id, CancellationToken ct) =>
        await unitOfWork.GetRepository<Script>().Table
            .Include(s => s.TargetDatabase).ThenInclude(d => d.Release)
            .FirstOrDefaultAsync(s => s.ID == id, ct)
        ?? throw new DomainNotFoundException("Script", id);

    public static async Task EnsureExistsAsync<T>(this IUnitOfWork unitOfWork, Guid id, string entityName, CancellationToken ct)
        where T : Domain.Common.BaseEntity
    {
        if (!await unitOfWork.GetRepository<T>().TableNoTracking.AnyAsync(e => e.ID == id, ct))
        {
            throw new DomainNotFoundException(entityName, id);
        }
    }
}
