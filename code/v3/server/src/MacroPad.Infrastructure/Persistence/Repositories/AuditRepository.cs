using Microsoft.EntityFrameworkCore;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Maintenance;

namespace MacroPad.Infrastructure.Persistence;

public sealed class AuditRepository(MacroPadDbContext db) : IAuditRepository
{
    public async Task LogAsync(AuditRecord record, CancellationToken ct)
    {
        db.AuditLogs.Add(new AuditLogEntity
        {
            Id = record.Id == Guid.Empty ? Guid.NewGuid() : record.Id,
            Timestamp = record.Timestamp.ToUniversalTime(),
            Category = record.Category,
            Action = record.Action,
            Detail = record.Detail,
            DeviceId = record.DeviceId
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task<int> PurgeLogsOlderThanAsync(DateTimeOffset cutoff, CancellationToken ct)
    {
        var utcCutoff = cutoff.ToUniversalTime();
        var expired = await Task.Run(() => db.AuditLogs
            .AsEnumerable()
            .Where(x => x.Timestamp < utcCutoff)
            .ToList(), ct);

        if (expired.Count == 0) return 0;

        db.AuditLogs.RemoveRange(expired);
        await db.SaveChangesAsync(ct);
        return expired.Count;
    }

    public async Task<IReadOnlyList<AuditRecord>> GetRecentLogsAsync(int count, CancellationToken ct)
    {
        var entities = await Task.Run(() => db.AuditLogs
            .AsNoTracking()
            .AsEnumerable()
            .OrderByDescending(x => x.Timestamp)
            .Take(count)
            .ToList(), ct);

        return entities.Select(x => new AuditRecord(
            x.Id,
            x.Timestamp,
            x.Category,
            x.Action,
            x.Detail,
            x.DeviceId
        )).ToArray();
    }
}
