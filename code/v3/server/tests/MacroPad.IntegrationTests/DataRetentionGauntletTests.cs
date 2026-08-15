using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;
using MacroPad.Application.Maintenance;
using MacroPad.Infrastructure.Persistence;
using Xunit;

namespace MacroPad.IntegrationTests;

public sealed class DataRetentionGauntletTests
{
    [Fact]
    public async Task Gauntlet_Zero_Data_Boundary_Purge_Succeeds_Without_Exceptions()
    {
        await using var connection = await OpenConnectionAsync();
        await using var context = CreateContext(connection);
        await context.Database.MigrateAsync();

        var execRepo = new ExecutionRepository(context);
        var auditRepo = new AuditRepository(context);
        var handler = new PurgeExpiredDataHandler(execRepo, auditRepo, new FixedClock(DateTimeOffset.UtcNow), new DataRetentionOptions());

        var result = await handler.ExecuteAsync(CancellationToken.None);

        Assert.Equal(0, result.ExecutionsPurgedCount);
        Assert.Equal(0, result.AuditLogsPurgedCount);
    }

    [Fact]
    public async Task Gauntlet_Exact_Boundary_Thresholds_Evaluated_Precisely()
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
        var clock = new FixedClock(now);

        // 23h 59m 59s ago -> preserved (within 24h)
        var freshExec = new ExecutionRecord(Guid.NewGuid(), Guid.NewGuid(), macro.Id, ExecutionStatus.Completed, now.AddHours(-23).AddMinutes(-59), null, null, null, null);
        // 24h 00m 01s ago -> purged
        var expiredExec = new ExecutionRecord(Guid.NewGuid(), Guid.NewGuid(), macro.Id, ExecutionStatus.Completed, now.AddHours(-24).AddSeconds(-1), null, null, null, null);

        await execRepo.InsertAcceptedAsync(freshExec, CancellationToken.None);
        await execRepo.InsertAcceptedAsync(expiredExec, CancellationToken.None);

        // 29d 23h ago -> preserved (within 30d)
        var freshAudit = new AuditRecord(Guid.NewGuid(), now.AddDays(-29).AddHours(-23), "Audit", "Action", "Fresh");
        // 30d 00h 01s ago -> purged
        var expiredAudit = new AuditRecord(Guid.NewGuid(), now.AddDays(-30).AddSeconds(-1), "Audit", "Action", "Expired");

        await auditRepo.LogAsync(freshAudit, CancellationToken.None);
        await auditRepo.LogAsync(expiredAudit, CancellationToken.None);

        var handler = new PurgeExpiredDataHandler(execRepo, auditRepo, clock, new DataRetentionOptions { ExecutionRetentionHours = 24, AuditLogRetentionDays = 30, Enabled = true });
        var result = await handler.ExecuteAsync(CancellationToken.None);

        Assert.Equal(1, result.ExecutionsPurgedCount);
        Assert.Equal(1, result.AuditLogsPurgedCount);

        Assert.NotNull(await execRepo.FindByDeviceAndRequestAsync(freshExec.DeviceId, freshExec.RequestId, CancellationToken.None));
        Assert.Null(await execRepo.FindByDeviceAndRequestAsync(expiredExec.DeviceId, expiredExec.RequestId, CancellationToken.None));

        var logs = await auditRepo.GetRecentLogsAsync(10, CancellationToken.None);
        Assert.Contains(logs, l => l.Id == freshAudit.Id);
        Assert.DoesNotContain(logs, l => l.Id == expiredAudit.Id);
    }

    [Fact]
    public async Task Gauntlet_Batching_And_High_Volume_Purge_Executes_Without_Locking()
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
        var now = DateTimeOffset.UtcNow;

        for (int i = 0; i < 100; i++)
        {
            await execRepo.InsertAcceptedAsync(new ExecutionRecord(Guid.NewGuid(), Guid.NewGuid(), macro.Id, ExecutionStatus.Completed, now.AddHours(-30), null, null, null, null), CancellationToken.None);
            await auditRepo.LogAsync(new AuditRecord(Guid.NewGuid(), now.AddDays(-40), "Bulk", "Action", $"Detail {i}"), CancellationToken.None);
        }

        var handler = new PurgeExpiredDataHandler(execRepo, auditRepo, new FixedClock(now), new DataRetentionOptions());
        var result = await handler.ExecuteAsync(CancellationToken.None);

        Assert.Equal(100, result.ExecutionsPurgedCount);
        Assert.Equal(100, result.AuditLogsPurgedCount);
    }

    [Fact]
    public async Task Gauntlet_Cancellation_Token_Interrupts_Gracefully()
    {
        await using var connection = await OpenConnectionAsync();
        await using var context = CreateContext(connection);
        await context.Database.MigrateAsync();

        var execRepo = new ExecutionRepository(context);
        var auditRepo = new AuditRepository(context);

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var handler = new PurgeExpiredDataHandler(execRepo, auditRepo, new FixedClock(DateTimeOffset.UtcNow), new DataRetentionOptions());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await handler.ExecuteAsync(cts.Token));
    }

    private static async Task<SqliteConnection> OpenConnectionAsync()
    {
        var connection = new SqliteConnection($"Data Source={Path.Combine(Path.GetTempPath(), $"macropad-gauntlet-{Guid.NewGuid():N}.db")}");
        await connection.OpenAsync();
        return connection;
    }

    private static MacroPadDbContext CreateContext(SqliteConnection connection)
    {
        var context = new MacroPadDbContext(new DbContextOptionsBuilder<MacroPadDbContext>().UseSqlite(connection).Options);
        context.ApplyOperationalPragmasAsync().GetAwaiter().GetResult();
        return context;
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow => utcNow;
    }
}
