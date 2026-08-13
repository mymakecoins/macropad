using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;
using MacroPad.Infrastructure.Persistence;
using MacroPad.Infrastructure.Recovery;

namespace MacroPad.IntegrationTests;

public sealed class RecoveryTests
{
    private static readonly DateTimeOffset RecoveryTime = new(2026, 8, 12, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Startup_recovery_interrupts_accepted_and_started_records_without_replaying_them()
    {
        await using var connection = await OpenConnectionAsync();
        await using var context = CreateContext(connection);
        await context.Database.MigrateAsync();
        var repository = new ExecutionRepository(context);
        var macroId = await CreateMacroAsync(context);
        var completedAt = RecoveryTime.AddMinutes(-3);
        var accepted = Record(macroId, ExecutionStatus.Accepted, completedAt: null);
        var started = Record(macroId, ExecutionStatus.Started, startedAt: RecoveryTime.AddMinutes(-5), completedAt: completedAt);
        var completed = Record(macroId, ExecutionStatus.Completed, completedAt: RecoveryTime.AddHours(-2));
        var failed = Record(macroId, ExecutionStatus.Failed, completedAt: RecoveryTime.AddHours(-2));
        var interrupted = Record(macroId, ExecutionStatus.Interrupted, completedAt: RecoveryTime.AddHours(-2));
        var rejected = Record(macroId, ExecutionStatus.Rejected, completedAt: RecoveryTime.AddHours(-2));
        await repository.InsertAcceptedAsync(accepted, CancellationToken.None);
        await repository.InsertAcceptedAsync(started, CancellationToken.None);
        await repository.InsertAcceptedAsync(completed, CancellationToken.None);
        await repository.InsertAcceptedAsync(failed, CancellationToken.None);
        await repository.InsertAcceptedAsync(interrupted, CancellationToken.None);
        await repository.InsertAcceptedAsync(rejected, CancellationToken.None);

        await new ExecutionRecoveryService(repository, new FixedClock(RecoveryTime), NullLogger<ExecutionRecoveryService>.Instance)
            .RecoverAsync(CancellationToken.None);

        var recoveredAccepted = await repository.FindByDeviceAndRequestAsync(accepted.DeviceId, accepted.RequestId, CancellationToken.None);
        var recoveredStarted = await repository.FindByDeviceAndRequestAsync(started.DeviceId, started.RequestId, CancellationToken.None);
        Assert.NotNull(recoveredAccepted);
        Assert.NotNull(recoveredStarted);
        Assert.Equal(ExecutionStatus.Interrupted, recoveredAccepted.Status);
        Assert.Equal(ExecutionStatus.Interrupted, recoveredStarted.Status);
        Assert.Equal(RecoveryTime, recoveredAccepted.CompletedAt);
        Assert.Equal(completedAt, recoveredStarted.CompletedAt);
        Assert.Equal(ExecutionStatus.Completed, (await repository.FindByDeviceAndRequestAsync(completed.DeviceId, completed.RequestId, CancellationToken.None))!.Status);
        Assert.Equal(ExecutionStatus.Failed, (await repository.FindByDeviceAndRequestAsync(failed.DeviceId, failed.RequestId, CancellationToken.None))!.Status);
        Assert.Equal(ExecutionStatus.Interrupted, (await repository.FindByDeviceAndRequestAsync(interrupted.DeviceId, interrupted.RequestId, CancellationToken.None))!.Status);
        Assert.Equal(ExecutionStatus.Rejected, (await repository.FindByDeviceAndRequestAsync(rejected.DeviceId, rejected.RequestId, CancellationToken.None))!.Status);
    }

    [Fact]
    public async Task Retention_deletes_only_terminal_records_completed_more_than_24_hours_ago()
    {
        await using var connection = await OpenConnectionAsync();
        await using var context = CreateContext(connection);
        await context.Database.MigrateAsync();
        var repository = new ExecutionRepository(context);
        var macroId = await CreateMacroAsync(context);
        var old = RecoveryTime.AddHours(-25);
        var recent = RecoveryTime.AddHours(-23);
        var completed = Record(macroId, ExecutionStatus.Completed, completedAt: old);
        var failed = Record(macroId, ExecutionStatus.Failed, completedAt: old);
        var interrupted = Record(macroId, ExecutionStatus.Interrupted, completedAt: old);
        var rejected = Record(macroId, ExecutionStatus.Rejected, completedAt: old);
        var recentCompleted = Record(macroId, ExecutionStatus.Completed, completedAt: recent);
        var accepted = Record(macroId, ExecutionStatus.Accepted, completedAt: null);
        var started = Record(macroId, ExecutionStatus.Started, startedAt: old, completedAt: null);
        foreach (var record in new[] { completed, failed, interrupted, rejected, recentCompleted, accepted, started })
            await repository.InsertAcceptedAsync(record, CancellationToken.None);

        await new ExecutionRetentionService(context, new FixedClock(RecoveryTime), NullLogger<ExecutionRetentionService>.Instance)
            .PruneAsync(CancellationToken.None);

        var records = await context.Executions.AsNoTracking().OrderBy(x => x.RequestId).ToListAsync();
        Assert.DoesNotContain(records, x => x.RequestId is var id && id == completed.RequestId);
        Assert.DoesNotContain(records, x => x.RequestId is var id && id == failed.RequestId);
        Assert.DoesNotContain(records, x => x.RequestId is var id && id == interrupted.RequestId);
        Assert.DoesNotContain(records, x => x.RequestId is var id && id == rejected.RequestId);
        Assert.Contains(records, x => x.RequestId == recentCompleted.RequestId && x.Status == (int)ExecutionStatus.Completed);
        Assert.Contains(records, x => x.RequestId == accepted.RequestId && x.Status == (int)ExecutionStatus.Accepted);
        Assert.Contains(records, x => x.RequestId == started.RequestId && x.Status == (int)ExecutionStatus.Started);
    }

    private static ExecutionRecord Record(Guid macroId, ExecutionStatus status, DateTimeOffset? startedAt = null, DateTimeOffset? completedAt = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), macroId, status, RecoveryTime.AddHours(-26), startedAt, completedAt, null, null);

    private static async Task<Guid> CreateMacroAsync(MacroPadDbContext context)
    {
        var macro = new ConfigurationEntity { Id = Guid.NewGuid(), Version = 1, PageCount = 1, UpdatedAt = RecoveryTime };
        context.Configurations.Add(macro);
        await context.SaveChangesAsync();
        return macro.Id;
    }

    private static async Task<SqliteConnection> OpenConnectionAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        return connection;
    }

    private static MacroPadDbContext CreateContext(SqliteConnection connection) =>
        new(new DbContextOptionsBuilder<MacroPadDbContext>().UseSqlite(connection).Options);

    private sealed class FixedClock(DateTimeOffset utcNow) : IClock { public DateTimeOffset UtcNow { get; } = utcNow; }
}
