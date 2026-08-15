using Microsoft.EntityFrameworkCore;
using MacroPad.Application.Abstractions;
using MacroPad.Domain.Access;

namespace MacroPad.Infrastructure.Persistence;

public sealed class DeviceRepository(MacroPadDbContext db) : IDeviceRepository, IDeviceTokenStore
{
    public async Task SaveDeviceAsync(AuthorizedDevice device, CancellationToken ct)
    {
        var entity = new DeviceEntity
        {
            Id = device.Id,
            Name = device.Name,
            InstallationId = device.InstallationId,
            TokenHash = device.TokenHash,
            CreatedAt = device.CreatedAtUtc,
            LastSeenAt = device.LastSeenAtUtc,
            RevokedAt = device.RevokedAtUtc
        };

        db.Devices.Add(entity);
        await db.SaveChangesAsync(ct);
    }

    public async Task<AuthorizedDevice?> FindByIdAsync(Guid deviceId, CancellationToken ct)
    {
        var entity = await db.Devices.AsNoTracking().SingleOrDefaultAsync(x => x.Id == deviceId, ct);
        return entity is null ? null : MapToDomain(entity);
    }

    public async Task<AuthorizedDevice?> FindByTokenHashAsync(string tokenHash, CancellationToken ct)
    {
        var entity = await db.Devices.AsNoTracking()
            .SingleOrDefaultAsync(x => x.TokenHash == tokenHash && x.RevokedAt == null, ct);
        return entity is null ? null : MapToDomain(entity);
    }

    public async Task<IReadOnlyList<AuthorizedDevice>> ListDevicesAsync(CancellationToken ct)
    {
        var entities = await db.Devices.AsNoTracking().ToListAsync(ct);
        return entities.Select(MapToDomain).OrderByDescending(x => x.CreatedAtUtc).ToList();
    }

    public async Task UpdateDeviceAsync(AuthorizedDevice device, CancellationToken ct)
    {
        var entity = await db.Devices.SingleOrDefaultAsync(x => x.Id == device.Id, ct);
        if (entity is null)
        {
            return;
        }

        entity.Name = device.Name;
        entity.LastSeenAt = device.LastSeenAtUtc;
        entity.RevokedAt = device.RevokedAtUtc;

        await db.SaveChangesAsync(ct);
    }

    private static AuthorizedDevice MapToDomain(DeviceEntity entity) =>
        AuthorizedDevice.Rehydrate(
            entity.Id,
            entity.Name,
            entity.InstallationId,
            entity.TokenHash,
            entity.CreatedAt,
            entity.LastSeenAt,
            entity.RevokedAt);
}
