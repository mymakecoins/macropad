using MacroPad.Domain.Access;

namespace MacroPad.Application.Abstractions;

public interface IDeviceTokenStore
{
    Task<AuthorizedDevice?> FindByTokenHashAsync(string tokenHash, CancellationToken ct);
}

public interface ITokenHasher
{
    string Hash(string rawToken);
}

public interface IPairingSessionStore
{
    Task SaveSessionAsync(PairingSession session, CancellationToken ct);
    Task<PairingSession?> GetActiveSessionAsync(Guid sessionId, CancellationToken ct);
    Task UpdateSessionAsync(PairingSession session, CancellationToken ct);
}

public interface IDeviceRepository
{
    Task SaveDeviceAsync(AuthorizedDevice device, CancellationToken ct);
    Task<AuthorizedDevice?> FindByIdAsync(Guid deviceId, CancellationToken ct);
    Task<AuthorizedDevice?> FindByTokenHashAsync(string tokenHash, CancellationToken ct);
    Task<IReadOnlyList<AuthorizedDevice>> ListDevicesAsync(CancellationToken ct);
    Task UpdateDeviceAsync(AuthorizedDevice device, CancellationToken ct);
}
