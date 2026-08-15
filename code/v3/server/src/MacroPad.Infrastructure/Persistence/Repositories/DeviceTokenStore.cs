using Microsoft.EntityFrameworkCore;
using MacroPad.Application.Abstractions;
using MacroPad.Domain.Access;

namespace MacroPad.Infrastructure.Persistence;

public sealed class DeviceTokenStore(MacroPadDbContext db) : IDeviceTokenStore
{
    public async Task<AuthorizedDevice?> FindByTokenHashAsync(string tokenHash, CancellationToken ct)
    {
        var device = await db.Devices.AsNoTracking().SingleOrDefaultAsync(x => x.TokenHash == tokenHash && x.RevokedAt == null, ct);
        return device is null ? null : AuthorizedDevice.Rehydrate(
            device.Id,
            device.Name,
            device.InstallationId,
            device.TokenHash,
            device.CreatedAt,
            device.LastSeenAt,
            device.RevokedAt);
    }
}
