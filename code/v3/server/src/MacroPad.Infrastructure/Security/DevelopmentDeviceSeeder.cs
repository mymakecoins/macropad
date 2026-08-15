using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using MacroPad.Infrastructure.Persistence;

namespace MacroPad.Infrastructure.Security;

public sealed record DevelopmentDeviceSeedResult(Guid DeviceId, string? RawToken);

public sealed class DevelopmentDeviceSeeder(TokenHasher hasher)
{
    public async Task<DevelopmentDeviceSeedResult?> SeedAsync(MacroPadDbContext db, string environmentName, CancellationToken ct, string? configuredToken = null)
    {
        if (string.Equals(environmentName, "Production", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Development device seed is forbidden in Production.");
        }

        var existing = await db.Devices.OrderBy(x => x.Id).FirstOrDefaultAsync(ct);
        if (existing is not null) return new DevelopmentDeviceSeedResult(existing.Id, null);

        var rawToken = string.IsNullOrWhiteSpace(configuredToken)
            ? $"dev_{Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant()}"
            : configuredToken;
        var device = new DeviceEntity
        {
            Id = Guid.NewGuid(),
            Name = "Development Device",
            InstallationId = Guid.NewGuid(),
            TokenHash = hasher.Hash(rawToken),
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.Devices.Add(device);
        await db.SaveChangesAsync(ct);
        var exposesRawToken = string.Equals(environmentName, "Development", StringComparison.OrdinalIgnoreCase)
            || string.Equals(environmentName, "Test", StringComparison.OrdinalIgnoreCase);
        return new DevelopmentDeviceSeedResult(device.Id, exposesRawToken ? rawToken : null);
    }
}
