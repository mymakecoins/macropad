using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;
using MacroPad.Infrastructure.Persistence;

namespace MacroPad.Infrastructure.Recovery;

public sealed class ExecutionRetentionService(
    MacroPadDbContext db,
    IClock clock,
    ILogger<ExecutionRetentionService> logger)
{
    public async Task PruneAsync(CancellationToken ct)
    {
        var cutoff = clock.UtcNow.AddHours(-24);
        var terminalRecords = await db.Executions
            .Where(record =>
                record.Status == (int)ExecutionStatus.Completed ||
                record.Status == (int)ExecutionStatus.Failed ||
                record.Status == (int)ExecutionStatus.Interrupted ||
                record.Status == (int)ExecutionStatus.Rejected)
            .ToListAsync(ct);
        var expired = terminalRecords
            .Where(record => record.CompletedAt is { } completedAt && completedAt < cutoff)
            .ToArray();
        db.Executions.RemoveRange(expired);
        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Pruned {PrunedExecutionCount} terminal execution records past retention.",
            expired.Length);
    }
}
