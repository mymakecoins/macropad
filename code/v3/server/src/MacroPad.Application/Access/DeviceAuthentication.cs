using MacroPad.Application.Abstractions;

namespace MacroPad.Application.Access;

public sealed record AuthorizedDevice(Guid DeviceId);

public sealed class DeviceAuthentication(IDeviceTokenStore tokenStore)
{
    public Task<AuthorizedDevice?> AuthenticateByTokenHashAsync(string tokenHash, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);
        return tokenStore.FindByTokenHashAsync(tokenHash, ct);
    }
}
