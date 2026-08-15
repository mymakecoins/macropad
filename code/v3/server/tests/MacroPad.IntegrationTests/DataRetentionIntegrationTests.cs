using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;
using MacroPad.Application.Maintenance;
using MacroPad.Infrastructure.Persistence;

using Xunit;

namespace MacroPad.IntegrationTests;

public sealed class DataRetentionIntegrationTests
{
    [Fact]
    public async Task ExecutionRepository_Purges_Only_Records_Older_Than_24h_Cutoff()
    {
        await using var connection = await OpenConnectionAsync();
        await using var context = CreateContext(connection);
        await context.Database.MigrateAsync();

        var configRepo = new ConfigurationRepository(context);
        var macro = await configRepo.CreateAsync(new MacroPad.Domain.Configuration.MacroPadConfiguration([
            new MacroPad.Domain.Configuration.MacroPage([new MacroPad.Domain.Configuration.MacroButton([])])
        ]), CancellationToken.None);

        var execRepo = new ExecutionRepository(context);
        var now = DateTimeOffset.UtcNow;
        var cutoff = now.AddHours(-24);

        // 1. Expired execution (25h ago)
        var oldRecord = new ExecutionRecord(Guid.NewGuid(), Guid.NewGuid(), macro.Id, ExecutionStatus.Completed, now.AddHours(-25), now.AddHours(-25), now.AddHours(-25), null, TimeSpan.FromMilliseconds(100));
        await execRepo.InsertAcceptedAsync(oldRecord, CancellationToken.None);

        // 2. Fresh execution (1h ago)
        var freshRecord = new ExecutionRecord(Guid.NewGuid(), Guid.NewGuid(), macro.Id, ExecutionStatus.Completed, now.AddHours(-1), now.AddHours(-1), now.AddHours(-1), null, TimeSpan.FromMilliseconds(50));
        await execRepo.InsertAcceptedAsync(freshRecord, CancellationToken.None);

        // Act
        var purgedCount = await execRepo.PurgeExecutionsOlderThanAsync(cutoff, CancellationToken.None);

        // Assert
        Assert.Equal(1, purgedCount);
        Assert.Null(await execRepo.FindByDeviceAndRequestAsync(oldRecord.DeviceId, oldRecord.RequestId, CancellationToken.None));
        Assert.NotNull(await execRepo.FindByDeviceAndRequestAsync(freshRecord.DeviceId, freshRecord.RequestId, CancellationToken.None));
    }

    [Fact]
    public async Task AuditRepository_Purges_Only_Logs_Older_Than_30d_Cutoff()
    {
        await using var connection = await OpenConnectionAsync();
        await using var context = CreateContext(connection);
        await context.Database.MigrateAsync();

        var auditRepo = new AuditRepository(context);
        var now = DateTimeOffset.UtcNow;
        var cutoff = now.AddDays(-30);

        // 1. Expired audit log (31 days ago)
        var oldAudit = new AuditRecord(Guid.NewGuid(), now.AddDays(-31), "Security", "DeviceRevoked", "Old device revoked");
        await auditRepo.LogAsync(oldAudit, CancellationToken.None);

        // 2. Fresh audit log (10 days ago)
        var freshAudit = new AuditRecord(Guid.NewGuid(), now.AddDays(-10), "Security", "DevicePaired", "Fresh device paired");
        await auditRepo.LogAsync(freshAudit, CancellationToken.None);

        // Act
        var purgedCount = await auditRepo.PurgeLogsOlderThanAsync(cutoff, CancellationToken.None);

        // Assert
        Assert.Equal(1, purgedCount);

        var recentLogs = await auditRepo.GetRecentLogsAsync(10, CancellationToken.None);
        var singleLog = Assert.Single(recentLogs);
        Assert.Equal(freshAudit.Id, singleLog.Id);
    }

    [Fact]
    public async Task PurgeExpiredDataHandler_Performs_Complete_Maintenance_Cycle_On_Real_Sqlite()
    {
        await using var connection = await OpenConnectionAsync();
        await using var context = CreateContext(connection);
        await context.Database.MigrateAsync();

        var configRepo = new ConfigurationRepository(context);
        var macro = await configRepo.CreateAsync(new MacroPad.Domain.Configuration.MacroPadConfiguration([
            new MacroPad.Domain.Configuration.MacroPage([new MacroPad.Domain.Configuration.MacroButton([])])
        ]), CancellationToken.None);

        var execRepo = new ExecutionRepository(context);
        var auditRepo = new AuditRepository(context);

        var now = new DateTimeOffset(2026, 8, 15, 12, 0, 0, TimeSpan.Zero);
        var testClock = new TestClock(now);

        // Seed old executions (>24h)
        await execRepo.InsertAcceptedAsync(new ExecutionRecord(Guid.NewGuid(), Guid.NewGuid(), macro.Id, ExecutionStatus.Completed, now.AddHours(-26), now.AddHours(-26), now.AddHours(-26), null, TimeSpan.FromMilliseconds(10)), CancellationToken.None);
        // Seed old audit log (>30d)
        await auditRepo.LogAsync(new AuditRecord(Guid.NewGuid(), now.AddDays(-32), "System", "Test", "Old log"), CancellationToken.None);

        var options = new DataRetentionOptions { ExecutionRetentionHours = 24, AuditLogRetentionDays = 30, Enabled = true };
        var handler = new PurgeExpiredDataHandler(execRepo, auditRepo, testClock, options);

        // Act
        var result = await handler.ExecuteAsync(CancellationToken.None);

        // Assert
        Assert.Equal(1, result.ExecutionsPurgedCount);
        Assert.Equal(1, result.AuditLogsPurgedCount);

        // Check maintenance log was created for the purge action
        var recentLogs = await auditRepo.GetRecentLogsAsync(10, CancellationToken.None);
        Assert.Contains(recentLogs, l => l.Category == "Maintenance" && l.Action == "DataPurgeExecuted");
    }

    private static async Task<SqliteConnection> OpenConnectionAsync()
    {
        var connection = new SqliteConnection($"Data Source={Path.Combine(Path.GetTempPath(), $"macropad-retention-{Guid.NewGuid():N}.db")}");
        await connection.OpenAsync();
        return connection;
    }

    private static MacroPadDbContext CreateContext(SqliteConnection connection)
    {
        var context = new MacroPadDbContext(new DbContextOptionsBuilder<MacroPadDbContext>().UseSqlite(connection).Options);
        context.ApplyOperationalPragmasAsync().GetAwaiter().GetResult();
        return context;
    }

    private sealed class TestClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow => now;
    }
}
