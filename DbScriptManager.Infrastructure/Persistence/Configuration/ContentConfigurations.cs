using DbScriptManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static DbScriptManager.Infrastructure.Persistence.Configuration.EntityConfigurationExtensions;

namespace DbScriptManager.Infrastructure.Persistence.Configuration;

internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ConfigureAuditable();
        builder.Property(p => p.Name).HasMaxLength(Project.NameMaxLength).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(Project.DescriptionMaxLength).IsRequired();
        builder.HasIndex(p => p.Name).IsUnique().HasFilter(NotDeletedFilter);
    }
}

internal sealed class ReleaseConfiguration : IEntityTypeConfiguration<Release>
{
    public void Configure(EntityTypeBuilder<Release> builder)
    {
        builder.ConfigureAuditable();
        builder.Property(r => r.Name).HasMaxLength(Release.NameMaxLength).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(Release.DescriptionMaxLength).IsRequired();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(EnumMaxLength);
        builder.Property(r => r.CompletedBy).HasMaxLength(ActorMaxLength);
        builder.Ignore(r => r.IsCompleted);

        builder.HasOne(r => r.Project)
            .WithMany(p => p.Releases)
            .HasForeignKey(r => r.ProjectID)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => new { r.ProjectID, r.Name }).IsUnique().HasFilter(NotDeletedFilter);
    }
}

internal sealed class TargetDatabaseConfiguration : IEntityTypeConfiguration<TargetDatabase>
{
    public void Configure(EntityTypeBuilder<TargetDatabase> builder)
    {
        builder.ConfigureAuditable();
        builder.Property(d => d.Name).HasMaxLength(TargetDatabase.NameMaxLength).IsRequired();
        builder.Property(d => d.Description).HasMaxLength(TargetDatabase.DescriptionMaxLength).IsRequired();

        builder.HasOne(d => d.Release)
            .WithMany(r => r.Databases)
            .HasForeignKey(d => d.ReleaseID)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(d => new { d.ReleaseID, d.Name }).IsUnique().HasFilter(NotDeletedFilter);
    }
}

internal sealed class ScriptConfiguration : IEntityTypeConfiguration<Script>
{
    public void Configure(EntityTypeBuilder<Script> builder)
    {
        builder.ConfigureAuditable();
        builder.Property(s => s.Name).HasMaxLength(Script.NameMaxLength).IsRequired();
        builder.Property(s => s.Description).HasMaxLength(Script.DescriptionMaxLength).IsRequired();
        builder.Property(s => s.Content).IsRequired();

        builder.HasOne(s => s.TargetDatabase)
            .WithMany(d => d.Scripts)
            .HasForeignKey(s => s.TargetDatabaseID)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(s => new { s.TargetDatabaseID, s.SortOrder });
    }
}

internal sealed class ScriptRevisionConfiguration : IEntityTypeConfiguration<ScriptRevision>
{
    public void Configure(EntityTypeBuilder<ScriptRevision> builder)
    {
        builder.HasKey(r => r.ID);
        builder.Property(r => r.Name).HasMaxLength(Script.NameMaxLength).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(Script.DescriptionMaxLength).IsRequired();
        builder.Property(r => r.Content).IsRequired();
        builder.Property(r => r.ChangedBy).HasMaxLength(ActorMaxLength).IsRequired();
        builder.Property(r => r.ChangeSource).HasConversion<string>().HasMaxLength(EnumMaxLength);

        // Foreign key without navigation: revisions are read by script id and outlive a soft-deleted script.
        builder.HasOne<Script>()
            .WithMany()
            .HasForeignKey(r => r.ScriptID)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => new { r.ScriptID, r.RevisionNumber }).IsUnique();
    }
}
