using MacroPad.Application.Access;

namespace MacroPad.Application.Abstractions;

public interface IDeviceTokenStore
{
    Task<AuthorizedDevice?> FindByTokenHashAsync(string tokenHash, CancellationToken ct);
}
