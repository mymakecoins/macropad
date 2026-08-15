using MacroPad.Application.Access;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;
using MacroPad.Domain.Access;
using MacroPad.Domain.Configuration;

namespace MacroPad.Application.Tests;

public sealed class ExecutionUseCasesTests
{
    [Fact]
    public async Task Missing_macro_is_rejected()
    {
        var handler = CreateRequestHandler();

        var result = await handler.HandleAsync(DeviceId, RequestId, MacroId, CancellationToken.None);

        Assert.Equal(ExecutionRequestOutcome.MacroNotFound, result.Outcome);
        Assert.Null(result.Record);
    }

    [Fact]
    public async Task New_request_persists_an_accepted_record()
    {
        var macros = new FakeMacroRepository { Snapshot = Snapshot };
        var executions = new FakeExecutionRepository();
        var handler = CreateRequestHandler(macros: macros, executions: executions);

        var result = await handler.HandleAsync(DeviceId, RequestId, MacroId, CancellationToken.None);

        Assert.Equal(ExecutionRequestOutcome.Accepted, result.Outcome);
        Assert.NotNull(executions.InsertedRecord);
        Assert.Equal(ExecutionStatus.Accepted, executions.InsertedRecord.Status);
        Assert.Equal(DeviceId, executions.InsertedRecord.DeviceId);
        Assert.Equal(RequestId, executions.InsertedRecord.RequestId);
        Assert.Equal(MacroId, executions.InsertedRecord.MacroId);
    }

    [Fact]
    public async Task Duplicate_request_returns_the_existing_record()
    {
        var existing = AcceptedRecord;
        var macros = new FakeMacroRepository { Snapshot = Snapshot };
        var executions = new FakeExecutionRepository { ExistingRecord = existing, RejectInsert = true };
        var handler = CreateRequestHandler(macros: macros, executions: executions);

        var result = await handler.HandleAsync(DeviceId, RequestId, MacroId, CancellationToken.None);

        Assert.Equal(ExecutionRequestOutcome.Duplicate, result.Outcome);
        Assert.Same(existing, result.Record);
    }

    [Fact]
    public async Task Executor_receives_the_persisted_snapshot()
    {
        var executions = new FakeExecutionRepository();
        var executor = new FakeInputExecutor { Result = ExecutionResult.Succeeded(TimeSpan.FromMilliseconds(15)) };
        var handler = new ExecuteAcceptedExecutionHandler(executions, executor, Clock);

        await handler.HandleAsync(new ExecutionJob(AcceptedRecord, Snapshot), CancellationToken.None);

        Assert.Same(Snapshot, executor.ReceivedSnapshot);
    }

    [Fact]
    public async Task Snapshot_handler_returns_the_server_snapshot()
    {
        var handler = new GetMacroSnapshotHandler(new FakeMacroRepository { Snapshot = Snapshot });

        var result = await handler.HandleAsync(MacroId, CancellationToken.None);

        Assert.Same(Snapshot, result);
    }

    [Fact]
    public async Task Executor_error_persists_a_failed_record()
    {
        var executions = new FakeExecutionRepository();
        var executor = new FakeInputExecutor { ExceptionToThrow = new InvalidOperationException("executor unavailable") };
        var handler = new ExecuteAcceptedExecutionHandler(executions, executor, Clock);

        var record = await handler.HandleAsync(new ExecutionJob(AcceptedRecord, Snapshot), CancellationToken.None);

        Assert.Equal(ExecutionStatus.Failed, record.Status);
        Assert.Equal("EXECUTION_FAILED", record.ErrorCode);
        Assert.Same(record, executions.UpdatedRecord);
    }

    [Fact]
    public async Task Completion_persistence_failure_is_propagated_without_becoming_an_executor_failure()
    {
        var executions = new FakeExecutionRepository { StatusToRejectOnUpdate = ExecutionStatus.Completed };
        var executor = new FakeInputExecutor { Result = ExecutionResult.Succeeded(TimeSpan.FromMilliseconds(15)) };
        var handler = new ExecuteAcceptedExecutionHandler(executions, executor, Clock);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.HandleAsync(new ExecutionJob(AcceptedRecord, Snapshot), CancellationToken.None));

        Assert.DoesNotContain(executions.UpdatedRecords, record => record.ErrorCode == "EXECUTION_FAILED");
    }

    [Fact]
    public async Task Authentication_returns_only_the_device_for_the_supplied_hash()
    {
        var expectedDevice = AuthorizedDevice.Create(DeviceId, "Test Device", Guid.NewGuid(), "correct-hash", DateTimeOffset.UtcNow);
        var store = new FakeDeviceTokenStore();
        store.DevicesByHash.Add("correct-hash", expectedDevice);
        var authentication = new DeviceAuthentication(store);

        var result = await authentication.AuthenticateByTokenHashAsync("correct-hash", CancellationToken.None);

        Assert.Same(expectedDevice, result);
    }

    private static RequestExecutionHandler CreateRequestHandler(
        FakeMacroRepository? macros = null,
        FakeExecutionRepository? executions = null) =>
        new(
            macros ?? new FakeMacroRepository(),
            executions ?? new FakeExecutionRepository(),
            new FakeExecutionQueue(),
            Clock);

    private static readonly Guid DeviceId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid RequestId = Guid.Parse("20000000-0000-0000-0000-000000000001");
    private static readonly Guid MacroId = Guid.Parse("30000000-0000-0000-0000-000000000001");
    private static readonly IClock Clock = new FakeClock(new DateTimeOffset(2026, 8, 12, 12, 0, 0, TimeSpan.Zero));
    private static readonly MacroSnapshot Snapshot = new(MacroId, new MacroPadConfiguration([new MacroPage([new MacroButton([])])]));
    private static readonly ExecutionRecord AcceptedRecord = new(
        DeviceId,
        RequestId,
        MacroId,
        ExecutionStatus.Accepted,
        new DateTimeOffset(2026, 8, 12, 11, 59, 0, TimeSpan.Zero),
        null,
        null,
        null,
        null);

    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private sealed class FakeMacroRepository : IMacroRepository
    {
        public MacroSnapshot? Snapshot { get; init; }

        public Task<MacroSnapshot?> GetSnapshotAsync(Guid macroId, CancellationToken ct) =>
            Task.FromResult(macroId == Snapshot?.Id ? Snapshot : null);
    }

    private sealed class FakeExecutionRepository : IExecutionRepository
    {
        public ExecutionRecord? ExistingRecord { get; init; }

        public bool RejectInsert { get; init; }

        public ExecutionRecord? InsertedRecord { get; private set; }

        public ExecutionRecord? UpdatedRecord { get; private set; }

        public List<ExecutionRecord> UpdatedRecords { get; } = [];

        public ExecutionStatus? StatusToRejectOnUpdate { get; init; }

        public Task<ExecutionRecord?> FindByDeviceAndRequestAsync(Guid deviceId, Guid requestId, CancellationToken ct) =>
            Task.FromResult(deviceId == ExistingRecord?.DeviceId && requestId == ExistingRecord.RequestId ? ExistingRecord : null);

        public Task InsertAcceptedAsync(ExecutionRecord record, CancellationToken ct)
        {
            if (RejectInsert)
            {
                throw new InvalidOperationException("A duplicate request must not be inserted.");
            }

            InsertedRecord = record;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(ExecutionRecord record, CancellationToken ct)
        {
            if (record.Status == StatusToRejectOnUpdate)
            {
                throw new InvalidOperationException("The completion record could not be persisted.");
            }

            UpdatedRecord = record;
            UpdatedRecords.Add(record);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<ExecutionRecord>> FindNonTerminalAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ExecutionRecord>>([]);

        public Task<int> PurgeExecutionsOlderThanAsync(DateTimeOffset cutoff, CancellationToken ct) =>
            Task.FromResult(0);
    }


    private sealed class FakeExecutionQueue : IExecutionQueue
    {
        public ValueTask<bool> EnqueueAsync(ExecutionJob job, CancellationToken ct) => ValueTask.FromResult(true);
    }

    private sealed class FakeInputExecutor : IInputExecutor
    {
        public ExecutionResult Result { get; init; } = ExecutionResult.Succeeded(TimeSpan.Zero);

        public Exception? ExceptionToThrow { get; init; }

        public MacroSnapshot? ReceivedSnapshot { get; private set; }

        public Task<ExecutionResult> ExecuteAsync(
            MacroSnapshot snapshot,
            MacroPad.Application.Execution.ExecutionContext context,
            CancellationToken ct)
        {
            ReceivedSnapshot = snapshot;
            return ExceptionToThrow is null
                ? Task.FromResult(Result)
                : Task.FromException<ExecutionResult>(ExceptionToThrow);
        }
    }

    private sealed class FakeDeviceTokenStore : IDeviceTokenStore
    {
        public Dictionary<string, AuthorizedDevice> DevicesByHash { get; } = [];

        public Task<AuthorizedDevice?> FindByTokenHashAsync(string tokenHash, CancellationToken ct) =>
            Task.FromResult(DevicesByHash.GetValueOrDefault(tokenHash));
    }
}
