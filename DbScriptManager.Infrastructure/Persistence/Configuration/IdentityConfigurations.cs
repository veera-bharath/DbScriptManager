using DbScriptManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static DbScriptManager.Infrastructure.Persistence.Configuration.EntityConfigurationExtensions;

namespace DbScriptManager.Infrastructure.Persistence.Configuration;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    private const int PasswordHashMaxLength = 200;

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ConfigureAuditable();
        builder.Property(u => u.UserName).HasMaxLength(User.UserNameMaxLength).IsRequired();
        builder.Property(u => u.DisplayName).HasMaxLength(User.DisplayNameMaxLength).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(PasswordHashMaxLength).IsRequired();
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(EnumMaxLength);
        builder.HasIndex(u => u.UserName).IsUnique();
    }
}

internal sealed class ProjectPermissionConfiguration : IEntityTypeConfiguration<ProjectPermission>
{
    public void Configure(EntityTypeBuilder<ProjectPermission> builder)
    {
        builder.ConfigureAuditable();
        builder.Ignore(p => p.Access);

        builder.HasOne(p => p.User)
            .WithMany()
            .HasForeignKey(p => p.UserID)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(p => p.Project)
            .WithMany()
            .HasForeignKey(p => p.ProjectID)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(p => new { p.UserID, p.ProjectID }).IsUnique();
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    private const int Sha256HexLength = 64;

    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.HasKey(t => t.ID);
        builder.Property(t => t.TokenHash).HasMaxLength(Sha256HexLength).IsFixedLength().IsRequired();
        builder.Ignore(t => t.WasRotated);

        builder.HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserID)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(t => t.TokenHash).IsUnique();
    }
}

internal sealed class ApiKeyConfiguration : IEntityTypeConfiguration<ApiKey>
{
    private const int Sha256HexLength = 64;

    public void Configure(EntityTypeBuilder<ApiKey> builder)
    {
        builder.HasKey(k => k.ID);
        builder.Property(k => k.Name).HasMaxLength(ApiKey.NameMaxLength).IsRequired();
        builder.Property(k => k.Prefix).HasMaxLength(ApiKey.PrefixLength).IsRequired();
        builder.Property(k => k.KeyHash).HasMaxLength(Sha256HexLength).IsFixedLength().IsRequired();

        builder.HasOne(k => k.User)
            .WithMany()
            .HasForeignKey(k => k.UserID)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(k => k.KeyHash).IsUnique();
    }
}

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    private const int EntityTypeMaxLength = 100;

    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLog");
        builder.HasKey(e => e.ID);
        builder.Property(e => e.EntityType).HasMaxLength(EntityTypeMaxLength).IsRequired();
        builder.Property(e => e.EntityName).HasMaxLength(FieldLimits.Name).IsRequired();
        builder.Property(e => e.Action).HasConversion<string>().HasMaxLength(EnumMaxLength);
        builder.Property(e => e.Actor).HasMaxLength(ActorMaxLength).IsRequired();
        builder.Property(e => e.Source).HasConversion<string>().HasMaxLength(EnumMaxLength);
        builder.Property(e => e.Details).IsRequired();
        builder.HasIndex(e => new { e.EntityType, e.EntityID });
        builder.HasIndex(e => e.At);
    }
}
