using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;
using MacroPad.Application.Maintenance;
using Xunit;

namespace MacroPad.Application.Tests;

public class DataRetentionUseCasesTests
{
    [Fact]
    public async Task PurgeExpiredData_ShouldCalculateCorrectCutoffsAndPurge()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 8, 15, 12, 0, 0, TimeSpan.Zero);
        var clock = new TestClock(now);
        var execRepo = new FakeExecutionRepository { PurgeReturnValue = 5 };
        var auditRepo = new FakeAuditRepository { PurgeReturnValue = 12 };

        var options = new DataRetentionOptions
        {
            ExecutionRetentionHours = 24,
            AuditLogRetentionDays = 30,
            Enabled = true
        };

        var handler = new PurgeExpiredDataHandler(execRepo, auditRepo, clock, options);

        // Act
        var result = await handler.ExecuteAsync(CancellationToken.None);

        // Assert
        Assert.Equal(5, result.ExecutionsPurgedCount);
        Assert.Equal(12, result.AuditLogsPurgedCount);
        Assert.Equal(now, result.ExecutedAt);

        Assert.Equal(now.AddHours(-24), execRepo.LastExecutionCutoff);
        Assert.Equal(now.AddDays(-30), auditRepo.LastAuditCutoff);
        Assert.Single(auditRepo.LoggedRecords);
        Assert.Equal("DataPurgeExecuted", auditRepo.LoggedRecords[0].Action);
    }

    [Fact]
    public async Task PurgeExpiredData_WhenDisabled_ShouldNotPurgeAnyData()
    {
        // Arrange
        var clock = new TestClock(DateTimeOffset.UtcNow);
        var execRepo = new FakeExecutionRepository();
        var auditRepo = new FakeAuditRepository();
        var options = new DataRetentionOptions { Enabled = false };
        var handler = new PurgeExpiredDataHandler(execRepo, auditRepo, clock, options);

        // Act
        var result = await handler.ExecuteAsync(CancellationToken.None);

        // Assert
        Assert.Equal(0, result.ExecutionsPurgedCount);
        Assert.Equal(0, result.AuditLogsPurgedCount);
        Assert.Null(execRepo.LastExecutionCutoff);
        Assert.Null(auditRepo.LastAuditCutoff);
    }

    [Fact]
    public async Task PurgeExpiredData_WithZeroItemsPurged_ShouldNotLogMaintenanceAuditRecord()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 8, 15, 12, 0, 0, TimeSpan.Zero);
        var clock = new TestClock(now);
        var execRepo = new FakeExecutionRepository { PurgeReturnValue = 0 };
        var auditRepo = new FakeAuditRepository { PurgeReturnValue = 0 };
        var options = new DataRetentionOptions { Enabled = true };
        var handler = new PurgeExpiredDataHandler(execRepo, auditRepo, clock, options);

        // Act
        var result = await handler.ExecuteAsync(CancellationToken.None);

        // Assert
        Assert.Equal(0, result.ExecutionsPurgedCount);
        Assert.Equal(0, result.AuditLogsPurgedCount);
        Assert.Empty(auditRepo.LoggedRecords);
    }

    private sealed class TestClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow => now;
    }

    private sealed class FakeExecutionRepository : IExecutionRepository
    {
        public int PurgeReturnValue { get; set; }
        public DateTimeOffset? LastExecutionCutoff { get; private set; }

        public Task<ExecutionRecord?> FindByDeviceAndRequestAsync(Guid deviceId, Guid requestId, CancellationToken ct) => Task.FromResult<ExecutionRecord?>(null);
        public Task InsertAcceptedAsync(ExecutionRecord record, CancellationToken ct) => Task.CompletedTask;
        public Task UpdateAsync(ExecutionRecord record, CancellationToken ct) => Task.CompletedTask;
        public Task<IReadOnlyList<ExecutionRecord>> FindNonTerminalAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ExecutionRecord>>([]);
        
        public Task<int> PurgeExecutionsOlderThanAsync(DateTimeOffset cutoff, CancellationToken ct)
        {
            LastExecutionCutoff = cutoff;
            return Task.FromResult(PurgeReturnValue);
        }
    }

    private sealed class FakeAuditRepository : IAuditRepository
    {
        public int PurgeReturnValue { get; set; }
        public DateTimeOffset? LastAuditCutoff { get; private set; }
        public List<AuditRecord> LoggedRecords { get; } = [];

        public Task LogAsync(AuditRecord record, CancellationToken ct)
        {
            LoggedRecords.Add(record);
            return Task.CompletedTask;
        }

        public Task<int> PurgeLogsOlderThanAsync(DateTimeOffset cutoff, CancellationToken ct)
        {
            LastAuditCutoff = cutoff;
            return Task.FromResult(PurgeReturnValue);
        }

        public Task<IReadOnlyList<AuditRecord>> GetRecentLogsAsync(int count, CancellationToken ct)
        {
            return Task.FromResult<IReadOnlyList<AuditRecord>>(LoggedRecords.Take(count).ToArray());
        }
    }
}
