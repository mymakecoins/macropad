using MacroPad.Application.Abstractions;

namespace MacroPad.Application.Maintenance;

public sealed record PurgeResult(
    int ExecutionsPurgedCount,
    int AuditLogsPurgedCount,
    DateTimeOffset ExecutedAt
);

public sealed class PurgeExpiredDataHandler(
    IExecutionRepository executionRepository,
    IAuditRepository auditRepository,
    IClock clock,
    DataRetentionOptions options)
{
    public async Task<PurgeResult> ExecuteAsync(CancellationToken ct = default)
    {
        if (!options.Enabled)
        {
            return new PurgeResult(0, 0, clock.UtcNow);
        }

        var now = clock.UtcNow;
        var executionCutoff = now.AddHours(-options.ExecutionRetentionHours);
        var auditCutoff = now.AddDays(-options.AuditLogRetentionDays);

        var executionsPurged = await executionRepository.PurgeExecutionsOlderThanAsync(executionCutoff, ct);
        var auditLogsPurged = await auditRepository.PurgeLogsOlderThanAsync(auditCutoff, ct);

        if (executionsPurged > 0 || auditLogsPurged > 0)
        {
            await auditRepository.LogAsync(new AuditRecord(
                Guid.NewGuid(),
                now,
                "Maintenance",
                "DataPurgeExecuted",
                $"Purger completed. Executions purged: {executionsPurged}, Audit logs purged: {auditLogsPurged}"
            ), ct);
        }

        return new PurgeResult(executionsPurged, auditLogsPurged, now);
    }
}
