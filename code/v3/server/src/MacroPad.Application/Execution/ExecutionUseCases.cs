using MacroPad.Application.Abstractions;
using MacroPad.Domain.Configuration;

namespace MacroPad.Application.Execution;

public sealed record MacroSnapshot(Guid Id, MacroPadConfiguration Configuration);

public enum ExecutionStatus
{
    Accepted,
    Started,
    Completed,
    Failed,
    Interrupted,
    Rejected
}

public sealed record ExecutionRecord(
    Guid DeviceId,
    Guid RequestId,
    Guid MacroId,
    ExecutionStatus Status,
    DateTimeOffset AcceptedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    string? ErrorCode,
    TimeSpan? Duration);

public sealed record ExecutionContext(Guid DeviceId, Guid RequestId, Guid MacroId);

public sealed record ExecutionResult(bool IsSuccess, TimeSpan Duration, string? ErrorCode)
{
    public static ExecutionResult Succeeded(TimeSpan duration) => new(true, duration, null);

    public static ExecutionResult Failed(string errorCode, TimeSpan duration) => new(false, duration, errorCode);
}

public sealed record ExecutionJob(ExecutionRecord Record, MacroSnapshot Snapshot);

public enum ExecutionRequestOutcome
{
    Accepted,
    Duplicate,
    MacroNotFound,
    QueueFull
}

public sealed record ExecutionRequestResult(ExecutionRequestOutcome Outcome, ExecutionRecord? Record);

public sealed class GetMacroSnapshotHandler(IMacroRepository macros)
{
    public Task<MacroSnapshot?> HandleAsync(Guid macroId, CancellationToken ct) => macros.GetSnapshotAsync(macroId, ct);
}

public sealed class RequestExecutionHandler(
    IMacroRepository macros,
    IExecutionRepository executions,
    IExecutionQueue queue,
    IClock clock,
    IExecutionEventPublisher? eventPublisher = null)
{
    public async Task<ExecutionRequestResult> HandleAsync(Guid deviceId, Guid requestId, Guid macroId, CancellationToken ct)
    {
        var existing = await executions.FindByDeviceAndRequestAsync(deviceId, requestId, ct);
        if (existing is not null)
        {
            return new ExecutionRequestResult(ExecutionRequestOutcome.Duplicate, existing);
        }

        var snapshot = await macros.GetSnapshotAsync(macroId, ct);
        if (snapshot is null)
        {
            return new ExecutionRequestResult(ExecutionRequestOutcome.MacroNotFound, null);
        }

        var accepted = new ExecutionRecord(
            deviceId,
            requestId,
            macroId,
            ExecutionStatus.Accepted,
            clock.UtcNow,
            null,
            null,
            null,
            null);
        await executions.InsertAcceptedAsync(accepted, ct);

        var wasEnqueued = await queue.EnqueueAsync(new ExecutionJob(accepted, snapshot), ct);
        var result = new ExecutionRequestResult(
            wasEnqueued ? ExecutionRequestOutcome.Accepted : ExecutionRequestOutcome.QueueFull,
            accepted);

        if (wasEnqueued)
        {
            eventPublisher?.Publish(accepted);
        }

        return result;
    }
}

public sealed class ExecuteAcceptedExecutionHandler(
    IExecutionRepository executions,
    IInputExecutor executor,
    IClock clock,
    IExecutionEventPublisher? eventPublisher = null)
{
    public async Task<ExecutionRecord> HandleAsync(ExecutionJob job, CancellationToken ct)
    {
        var started = job.Record with { Status = ExecutionStatus.Started, StartedAt = clock.UtcNow };
        await executions.UpdateAsync(started, ct);
        eventPublisher?.Publish(started);

        ExecutionResult result;
        try
        {
            result = await executor.ExecuteAsync(
                job.Snapshot,
                new ExecutionContext(started.DeviceId, started.RequestId, started.MacroId),
                ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            var failed = started with
            {
                Status = ExecutionStatus.Failed,
                CompletedAt = clock.UtcNow,
                ErrorCode = "EXECUTION_FAILED"
            };
            await executions.UpdateAsync(failed, ct);
            eventPublisher?.Publish(failed);
            return failed;
        }

        var completed = started with
        {
            Status = result.IsSuccess ? ExecutionStatus.Completed : ExecutionStatus.Failed,
            CompletedAt = clock.UtcNow,
            ErrorCode = result.ErrorCode,
            Duration = result.Duration
        };
        await executions.UpdateAsync(completed, ct);
        eventPublisher?.Publish(completed);
        return completed;
    }
}
