using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;
using MacroPad.Domain.Configuration;

namespace MacroPad.Application.Tests;

public sealed class ExecutionWorkerTests
{
    [Fact]
    public async Task Persists_started_before_executor_and_completed_afterwards()
    {
        var repository = new RecordingExecutionRepository();
        var executor = new RecordingExecutor(repository);
        var worker = new ExecutionWorker(repository, executor, new FixedClock());

        await worker.ProcessAsync(Job, CancellationToken.None);

        Assert.Equal([ExecutionStatus.Started, ExecutionStatus.Completed], repository.Updates.Select(x => x.Status));
        Assert.Equal(ExecutionStatus.Started, executor.StatusWhenCalled);
    }

    [Fact]
    public async Task Executor_failure_persists_failed_without_retrying()
    {
        var repository = new RecordingExecutionRepository();
        var executor = new RecordingExecutor(repository) { Failure = new InvalidOperationException("boom") };
        var worker = new ExecutionWorker(repository, executor, new FixedClock());

        await worker.ProcessAsync(Job, CancellationToken.None);

        Assert.Equal([ExecutionStatus.Started, ExecutionStatus.Failed], repository.Updates.Select(x => x.Status));
        Assert.Equal(1, executor.Calls);
    }

    [Fact]
    public async Task Persistence_failure_is_not_reexecuted()
    {
        var repository = new RecordingExecutionRepository { FailureStatus = ExecutionStatus.Completed };
        var executor = new RecordingExecutor(repository);
        var worker = new ExecutionWorker(repository, executor, new FixedClock());

        await Assert.ThrowsAsync<InvalidOperationException>(() => worker.ProcessAsync(Job, CancellationToken.None));

        Assert.Equal(1, executor.Calls);
        Assert.DoesNotContain(repository.Updates, x => x.Status == ExecutionStatus.Failed);
    }

    [Fact]
    public async Task Cancellation_is_propagated_and_is_not_reported_as_queue_full()
    {
        var queue = new MacroPad.Infrastructure.Execution.BoundedSerialExecutionQueue(1);
        await queue.EnqueueAsync(Job, CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await queue.EnqueueAsync(Job, cancellation.Token));
    }

    [Fact]
    public async Task Full_queue_returns_false_without_blocking()
    {
        var queue = new MacroPad.Infrastructure.Execution.BoundedSerialExecutionQueue(1);

        Assert.True(await queue.EnqueueAsync(Job, CancellationToken.None));
        Assert.False(await queue.EnqueueAsync(Job, CancellationToken.None));
    }

    [Fact]
    public async Task Fake_sink_records_metadata_without_text_parameters()
    {
        var sink = new MacroPad.Infrastructure.Execution.FakeExecutionSink();
        var executor = new MacroPad.Infrastructure.Execution.FakeInputExecutor(sink);
        var snapshot = new MacroSnapshot(MacroId, new MacroPadConfiguration([
            new MacroPage([new MacroButton([new MacroAction(MacroActionTypes.Text)])])
        ]));

        await executor.ExecuteAsync(snapshot, new MacroPad.Application.Execution.ExecutionContext(DeviceId, RequestId, MacroId), CancellationToken.None);

        var call = Assert.Single(sink.Calls);
        Assert.Equal(MacroActionTypes.Text, call.ActionType);
        Assert.Equal(["DeviceId", "RequestId", "MacroId", "ActionType"], typeof(MacroPad.Application.Abstractions.InputExecutionMetadata).GetProperties().Select(x => x.Name));
    }

    private static readonly Guid DeviceId = Guid.NewGuid();
    private static readonly Guid RequestId = Guid.NewGuid();
    private static readonly Guid MacroId = Guid.NewGuid();
    private static readonly ExecutionJob Job = new(
        new ExecutionRecord(DeviceId, RequestId, MacroId, ExecutionStatus.Accepted, DateTimeOffset.UtcNow, null, null, null, null),
        new MacroSnapshot(MacroId, new MacroPadConfiguration([new MacroPage([new MacroButton([])])])));

    private sealed class FixedClock : IClock { public DateTimeOffset UtcNow => DateTimeOffset.Parse("2026-08-12T12:00:00Z"); }

    private sealed class RecordingExecutor(RecordingExecutionRepository repository) : IInputExecutor
    {
        public int Calls { get; private set; }
        public ExecutionStatus? StatusWhenCalled { get; private set; }
        public Exception? Failure { get; init; }
        public Task<ExecutionResult> ExecuteAsync(MacroSnapshot snapshot, MacroPad.Application.Execution.ExecutionContext context, CancellationToken ct)
        {
            Calls++;
            StatusWhenCalled = repository.Updates.Last().Status;
            return Failure is null ? Task.FromResult(ExecutionResult.Succeeded(TimeSpan.FromMilliseconds(1))) : Task.FromException<ExecutionResult>(Failure);
        }
    }

    private sealed class RecordingExecutionRepository : IExecutionRepository
    {
        public List<ExecutionRecord> Updates { get; } = [];
        public ExecutionStatus? FailureStatus { get; init; }
        public Task<ExecutionRecord?> FindByDeviceAndRequestAsync(Guid deviceId, Guid requestId, CancellationToken ct) => Task.FromResult<ExecutionRecord?>(null);
        public Task InsertAcceptedAsync(ExecutionRecord record, CancellationToken ct) => Task.CompletedTask;
        public Task<IReadOnlyList<ExecutionRecord>> FindNonTerminalAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ExecutionRecord>>([]);
        public Task<int> PurgeExecutionsOlderThanAsync(DateTimeOffset cutoff, CancellationToken ct) => Task.FromResult(0);
        public Task UpdateAsync(ExecutionRecord record, CancellationToken ct)
        {
            if (record.Status == FailureStatus) throw new InvalidOperationException("persist failed");
            Updates.Add(record);
            return Task.CompletedTask;
        }
    }
}
