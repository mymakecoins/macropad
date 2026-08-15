using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MacroPad.Infrastructure.Persistence;

public sealed class MacroPadDbContext(DbContextOptions<MacroPadDbContext> options) : DbContext(options)
{
    public DbSet<ConfigurationEntity> Configurations => Set<ConfigurationEntity>();
    public DbSet<PageEntity> Pages => Set<PageEntity>();
    public DbSet<ButtonEntity> Buttons => Set<ButtonEntity>();
    public DbSet<ActionEntity> Actions => Set<ActionEntity>();
    public DbSet<ExecutionEntity> Executions => Set<ExecutionEntity>();
    public DbSet<DeviceEntity> Devices => Set<DeviceEntity>();
    public DbSet<PairingSessionEntity> PairingSessions => Set<PairingSessionEntity>();
    public DbSet<AuditLogEntity> AuditLogs => Set<AuditLogEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MacroPadDbContext).Assembly);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        NormalizeUtc();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        NormalizeUtc();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public async Task ApplyOperationalPragmasAsync(CancellationToken cancellationToken = default)
    {
        if (Database.GetDbConnection() is not SqliteConnection connection)
        {
            return;
        }

        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys=ON; PRAGMA journal_mode=WAL; PRAGMA busy_timeout=5000;";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private void NormalizeUtc()
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            foreach (var property in entry.Properties.Where(p => p.Metadata.ClrType == typeof(DateTimeOffset)))
            {
                if (property.CurrentValue is DateTimeOffset value)
                {
                    property.CurrentValue = value.ToUniversalTime();
                }
            }
        }
    }
}
