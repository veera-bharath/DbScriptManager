using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Domain.Common;
using DbScriptManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace DbScriptManager.Infrastructure.Persistence.Configuration;

/// <summary>
/// On every save: stamps Created/Modified columns and appends an <see cref="AuditLog"/> row
/// per changed entity, so no service has to remember to do either.
/// </summary>
public sealed class AuditSaveChangesInterceptor(ICurrentUserService currentUser, TimeProvider timeProvider)
    : SaveChangesInterceptor
{
    /// <summary>Bookkeeping columns whose changes are not user edits and don't deserve an audit entry.</summary>
    private static readonly HashSet<string> IgnoredProperties =
    [
        nameof(IAuditableEntity.Created),
        nameof(IAuditableEntity.CreatedBy),
        nameof(IAuditableEntity.Modified),
        nameof(IAuditableEntity.ModifiedBy),
        nameof(AuditableWithBaseEntity.RowVersion),
        nameof(User.FailedLoginCount),
        nameof(User.LockoutEndsAt)
    ];

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        RecordChanges(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        RecordChanges(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void RecordChanges(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var changedEntries = context.ChangeTracker.Entries<AuditableWithBaseEntity>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified)
            .ToList();

        foreach (var entry in changedEntries)
        {
            var changedProperties = ChangedPropertyNames(entry);
            if (entry.State == EntityState.Modified && changedProperties.Count == 0)
            {
                continue;
            }

            StampAuditColumns(entry, now);
            context.Set<AuditLog>().Add(CreateLogEntry(entry, changedProperties, now));
        }
    }

    private void StampAuditColumns(EntityEntry<AuditableWithBaseEntity> entry, DateTime now)
    {
        if (entry.State == EntityState.Added)
        {
            entry.Entity.Created = now;
            entry.Entity.CreatedBy = currentUser.UserName;
        }

        entry.Entity.Modified = now;
        entry.Entity.ModifiedBy = currentUser.UserName;
    }

    private AuditLog CreateLogEntry(EntityEntry<AuditableWithBaseEntity> entry, List<string> changedProperties, DateTime now) =>
        new()
        {
            EntityType = entry.Metadata.ClrType.Name,
            EntityID = entry.Entity.ID,
            EntityName = (entry.Entity as INamedEntity)?.Name ?? string.Empty,
            Action = DetermineAction(entry, changedProperties),
            Actor = currentUser.UserName,
            Source = currentUser.Source,
            At = now,
            Details = AuditDetails.Serialize(changedProperties)
        };

    private static AuditAction DetermineAction(EntityEntry<AuditableWithBaseEntity> entry, List<string> changedProperties)
    {
        if (entry.State == EntityState.Added)
        {
            return AuditAction.Created;
        }

        var wasSoftDeleted = entry.Entity.IsDeleted && changedProperties.Contains(nameof(IAuditableEntity.IsDeleted));
        return wasSoftDeleted ? AuditAction.Deleted : AuditAction.Updated;
    }

    private static List<string> ChangedPropertyNames(EntityEntry<AuditableWithBaseEntity> entry)
    {
        if (entry.State == EntityState.Added)
        {
            return [];
        }

        return entry.Properties
            .Where(p => p.IsModified && !IgnoredProperties.Contains(p.Metadata.Name))
            .Select(p => p.Metadata.Name)
            .ToList();
    }
}
