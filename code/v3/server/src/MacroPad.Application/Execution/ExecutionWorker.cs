using MacroPad.Application.Abstractions;

namespace MacroPad.Application.Execution;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

public sealed class ExecutionWorker(
    IExecutionRepository executions,
    IInputExecutor executor,
    IClock clock,
    IExecutionEventPublisher? eventPublisher = null)
{
    public Task ProcessAsync(ExecutionJob job, CancellationToken ct) =>
        new ExecuteAcceptedExecutionHandler(executions, executor, clock, eventPublisher).HandleAsync(job, ct);
}
