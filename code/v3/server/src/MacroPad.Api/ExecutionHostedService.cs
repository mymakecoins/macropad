using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;

namespace MacroPad.Api;

public sealed class ExecutionHostedService(
    IExecutionQueue queue,
    ExecutionWorker worker,
    ILogger<ExecutionHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (queue is not IAsyncEnumerable<ExecutionJob> jobs)
            throw new InvalidOperationException("The execution queue must expose its consumer stream.");

        await foreach (var job in jobs.WithCancellation(stoppingToken))
        {
            try { await worker.ProcessAsync(job, stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception exception) { logger.LogError(exception, "Execution job failed outside the executor"); }
        }
    }
}
