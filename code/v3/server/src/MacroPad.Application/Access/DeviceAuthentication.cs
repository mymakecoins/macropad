using MacroPad.Application.Abstractions;
using MacroPad.Domain.Access;

namespace MacroPad.Application.Access;

public sealed class DeviceAuthentication(IDeviceTokenStore tokenStore)
{
    public Task<AuthorizedDevice?> AuthenticateByTokenHashAsync(string tokenHash, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);
        return tokenStore.FindByTokenHashAsync(tokenHash, ct);
    }
}
