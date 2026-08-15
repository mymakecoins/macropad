using MacroPad.Application.Execution;

namespace MacroPad.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public interface IInputExecutor
{
    Task<ExecutionResult> ExecuteAsync(MacroSnapshot snapshot, MacroPad.Application.Execution.ExecutionContext context, CancellationToken ct);
}

public interface IExecutionQueue
{
    int Count => 0;
    ValueTask<bool> EnqueueAsync(ExecutionJob job, CancellationToken ct);
}

public sealed record InputExecutionMetadata(Guid DeviceId, Guid RequestId, Guid MacroId, string ActionType);

public interface IExecutionSink
{
    Task SendAsync(InputExecutionMetadata metadata, CancellationToken ct);
}
