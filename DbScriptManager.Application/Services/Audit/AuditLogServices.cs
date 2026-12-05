using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Application.Profiles;
using DbScriptManager.Domain.Entities;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Application.Services.Audit;

public class AuditLogServices(IUnitOfWork unitOfWork) : IAuditLogServices
{
    public async Task<AuditLogPageResponse> GetAuditLogAsync(AuditLogRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var matching = Filter(unitOfWork.GetRepository<AuditLog>().TableNoTracking, request);

        var entries = await matching
            .OrderByDescending(e => e.At)
            .ThenByDescending(e => e.ID)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(ct);

        return new AuditLogPageResponse
        {
            Items = entries.Select(e => e.ToResponse()).ToList(),
            TotalCount = await matching.CountAsync(ct)
        };
    }

    private static IQueryable<AuditLog> Filter(IQueryable<AuditLog> entries, AuditLogRequest request)
    {
        var search = TextInput.Clean(request.Search);
        if (search.Length > 0)
        {
            entries = entries.Where(e => e.Actor.Contains(search) || e.EntityName.Contains(search));
        }

        var entityType = TextInput.Clean(request.EntityType);
        if (entityType.Length > 0)
        {
            entries = entries.Where(e => e.EntityType == entityType);
        }

        if (request.Action is { } action)
        {
            entries = entries.Where(e => e.Action == action);
        }

        if (request.Source is { } source)
        {
            entries = entries.Where(e => e.Source == source);
        }

        if (request.From is { } from)
        {
            entries = entries.Where(e => e.At >= from);
        }

        if (request.To is { } to)
        {
            entries = entries.Where(e => e.At < to);
        }

        return entries;
    }
}
