using Microsoft.EntityFrameworkCore;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Access;

namespace MacroPad.Infrastructure.Persistence;

public sealed class DeviceTokenStore(MacroPadDbContext db) : IDeviceTokenStore
{
    public async Task<AuthorizedDevice?> FindByTokenHashAsync(string tokenHash, CancellationToken ct)
    {
        var device = await db.Devices.AsNoTracking().SingleOrDefaultAsync(x => x.TokenHash == tokenHash, ct);
        return device is null ? null : new AuthorizedDevice(device.Id);
    }
}
