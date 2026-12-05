using DbScriptManager.Domain.Common;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DbScriptManager.Infrastructure.Persistence.Configuration;

internal static class EntityConfigurationExtensions
{
    public const int ActorMaxLength = 100;
    public const int EnumMaxLength = 20;

    /// <summary>Filter that restricts unique indexes to rows that are not soft-deleted.</summary>
    public const string NotDeletedFilter = "[IsDeleted] = 0";

    /// <summary>Key, audit columns, row version, and a global filter that hides soft-deleted rows.</summary>
    public static void ConfigureAuditable<T>(this EntityTypeBuilder<T> builder) where T : AuditableWithBaseEntity
    {
        builder.HasKey(e => e.ID);
        builder.Property(e => e.CreatedBy).HasMaxLength(ActorMaxLength).IsRequired();
        builder.Property(e => e.ModifiedBy).HasMaxLength(ActorMaxLength).IsRequired();
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasQueryFilter(e => !e.IsDeleted);
    }
}
