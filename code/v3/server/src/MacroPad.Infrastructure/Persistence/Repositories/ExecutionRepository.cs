using Microsoft.EntityFrameworkCore;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;

namespace MacroPad.Infrastructure.Persistence;

public sealed class ExecutionRepository(MacroPadDbContext db) : IExecutionRepository, IMacroRepository
{
    public async Task<MacroSnapshot?> GetSnapshotAsync(Guid macroId, CancellationToken ct)
    {
        var entity = await db.Configurations.AsNoTracking().Include(x => x.Pages).ThenInclude(x => x.Buttons).ThenInclude(x => x.Actions).SingleOrDefaultAsync(x => x.Id == macroId, ct);
        return entity is null ? null : new MacroSnapshot(entity.Id, new MacroPad.Domain.Configuration.MacroPadConfiguration(entity.Pages.OrderBy(x => x.Position).Select(p => new MacroPad.Domain.Configuration.MacroPage(p.Buttons.OrderBy(x => x.Position).Select(b => new MacroPad.Domain.Configuration.MacroButton(b.Actions.OrderBy(x => x.Position).Select(a => new MacroPad.Domain.Configuration.MacroAction(a.Type))))))));
    }

    public async Task<ExecutionRecord?> FindByDeviceAndRequestAsync(Guid deviceId, Guid requestId, CancellationToken ct) =>
        ToRecord(await db.Executions.AsNoTracking().SingleOrDefaultAsync(x => x.DeviceId == deviceId && x.RequestId == requestId, ct));

    public async Task InsertAcceptedAsync(ExecutionRecord record, CancellationToken ct)
    {
        db.Executions.Add(ToEntity(record));
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(ExecutionRecord record, CancellationToken ct)
    {
        var entity = await db.Executions.SingleOrDefaultAsync(x => x.DeviceId == record.DeviceId && x.RequestId == record.RequestId, ct)
            ?? throw new DbUpdateConcurrencyException();
        entity.Status = (int)record.Status; entity.StartedAt = record.StartedAt; entity.CompletedAt = record.CompletedAt;
        entity.ErrorCode = record.ErrorCode; entity.DurationTicks = record.Duration?.Ticks;
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ExecutionRecord>> FindNonTerminalAsync(CancellationToken ct) =>
        (await db.Executions.AsNoTracking()
            .Where(x => x.Status == (int)ExecutionStatus.Accepted || x.Status == (int)ExecutionStatus.Started)
            .ToListAsync(ct))
        .Select(x => ToRecord(x)!).ToArray();

    private static ExecutionEntity ToEntity(ExecutionRecord record) => new()
    {
        Id = Guid.NewGuid(), DeviceId = record.DeviceId, RequestId = record.RequestId, MacroId = record.MacroId,
        Status = (int)record.Status, AcceptedAt = record.AcceptedAt.ToUniversalTime(), StartedAt = record.StartedAt?.ToUniversalTime(),
        CompletedAt = record.CompletedAt?.ToUniversalTime(), ErrorCode = record.ErrorCode, DurationTicks = record.Duration?.Ticks
    };

    private static ExecutionRecord? ToRecord(ExecutionEntity? entity) => entity is null ? null : new(
        entity.DeviceId, entity.RequestId, entity.MacroId, (ExecutionStatus)entity.Status, entity.AcceptedAt.ToUniversalTime(),
        entity.StartedAt?.ToUniversalTime(), entity.CompletedAt?.ToUniversalTime(), entity.ErrorCode,
        entity.DurationTicks is null ? null : TimeSpan.FromTicks(entity.DurationTicks.Value));
}
