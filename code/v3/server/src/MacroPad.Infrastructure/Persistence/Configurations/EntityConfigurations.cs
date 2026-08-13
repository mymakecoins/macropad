using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MacroPad.Infrastructure.Persistence.Configurations;

public sealed class ConfigurationEntityConfiguration : IEntityTypeConfiguration<ConfigurationEntity>
{
    public void Configure(EntityTypeBuilder<ConfigurationEntity> builder)
    {
        builder.ToTable("configurations", t => t.HasCheckConstraint("CK_configurations_page_count", "PageCount BETWEEN 1 AND 32"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.UpdatedAt).IsRequired();
        builder.HasMany(x => x.Pages).WithOne(x => x.Configuration).HasForeignKey(x => x.ConfigurationId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PageEntityConfiguration : IEntityTypeConfiguration<PageEntity>
{
    public void Configure(EntityTypeBuilder<PageEntity> builder)
    {
        builder.ToTable("pages", t => t.HasCheckConstraint("CK_pages_position", "Position BETWEEN 1 AND 32"));
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.ConfigurationId, x.Position }).IsUnique();
        builder.HasMany(x => x.Buttons).WithOne(x => x.Page).HasForeignKey(x => x.PageId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ButtonEntityConfiguration : IEntityTypeConfiguration<ButtonEntity>
{
    public void Configure(EntityTypeBuilder<ButtonEntity> builder)
    {
        builder.ToTable("buttons", t => t.HasCheckConstraint("CK_buttons_position", "Position BETWEEN 1 AND 32"));
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.PageId, x.Position }).IsUnique();
        builder.HasMany(x => x.Actions).WithOne(x => x.Button).HasForeignKey(x => x.ButtonId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ActionEntityConfiguration : IEntityTypeConfiguration<ActionEntity>
{
    public void Configure(EntityTypeBuilder<ActionEntity> builder)
    {
        builder.ToTable("actions", t => t.HasCheckConstraint("CK_actions_position", "Position BETWEEN 1 AND 8"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Type).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => new { x.ButtonId, x.Position }).IsUnique();
    }
}

public sealed class ExecutionEntityConfiguration : IEntityTypeConfiguration<ExecutionEntity>
{
    public void Configure(EntityTypeBuilder<ExecutionEntity> builder)
    {
        builder.ToTable("executions");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.DeviceId, x.RequestId }).IsUnique();
        builder.HasOne(x => x.Macro).WithMany().HasForeignKey(x => x.MacroId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DeviceEntityConfiguration : IEntityTypeConfiguration<DeviceEntity>
{
    public void Configure(EntityTypeBuilder<DeviceEntity> builder)
    {
        builder.ToTable("devices");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TokenHash).HasMaxLength(256).IsRequired();
        builder.HasIndex(x => x.TokenHash).IsUnique();
    }
}
