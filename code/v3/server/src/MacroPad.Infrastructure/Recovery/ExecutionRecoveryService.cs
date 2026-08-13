using Microsoft.Extensions.Logging;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;

namespace MacroPad.Infrastructure.Recovery;

public sealed class ExecutionRecoveryService(
    IExecutionRepository executions,
    IClock clock,
    ILogger<ExecutionRecoveryService> logger)
{
    public async Task RecoverAsync(CancellationToken ct)
    {
        var nonTerminalRecords = await executions.FindNonTerminalAsync(ct);
        foreach (var record in nonTerminalRecords)
        {
            var interrupted = record with
            {
                Status = ExecutionStatus.Interrupted,
                CompletedAt = record.CompletedAt ?? clock.UtcNow
            };
            await executions.UpdateAsync(interrupted, ct);
        }

        logger.LogInformation(
            "Interrupted {RecoveredExecutionCount} nonterminal execution records during startup recovery.",
            nonTerminalRecords.Count);
    }
}
