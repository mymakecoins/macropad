using System.Security.Cryptography;
using MacroPad.Application.Abstractions;
using MacroPad.Domain.Access;

namespace MacroPad.Application.Access;

public sealed record CreatePairingSessionResult(
    Guid SessionId,
    string Pin,
    string RawSecret,
    string CertificateFingerprint,
    DateTimeOffset ExpiresAtUtc);

public sealed class CreatePairingSessionHandler(
    IPairingSessionStore sessionStore,
    IClock clock,
    ITokenHasher tokenHasher)
{
    public async Task<CreatePairingSessionResult> HandleAsync(string certificateFingerprint, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(certificateFingerprint);

        var sessionId = Guid.NewGuid();
        var pin = RandomNumberGenerator.GetInt32(0, 1000000).ToString("D6");
        var rawSecret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var secretHash = tokenHasher.Hash(rawSecret);

        var now = clock.UtcNow;
        var session = PairingSession.Create(sessionId, pin, secretHash, certificateFingerprint, now);

        await sessionStore.SaveSessionAsync(session, ct);

        return new CreatePairingSessionResult(
            sessionId,
            pin,
            rawSecret,
            certificateFingerprint,
            session.ExpiresAtUtc);
    }
}

public sealed record ClaimDeviceCommand(
    Guid SessionId,
    string Pin,
    string RawSecret,
    string DeviceName,
    Guid InstallationId);

public sealed record ClaimDeviceResult(
    Guid DeviceId,
    string RawBearerToken,
    string DeviceName);

public sealed class ClaimDeviceHandler(
    IPairingSessionStore sessionStore,
    IDeviceRepository deviceRepository,
    IClock clock,
    ITokenHasher tokenHasher)
{
    public async Task<ClaimDeviceResult> HandleAsync(ClaimDeviceCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Pin);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.RawSecret);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.DeviceName);

        var session = await sessionStore.GetActiveSessionAsync(command.SessionId, ct);
        if (session is null || session.Pin != command.Pin.Trim())
        {
            throw new InvalidOperationException("Sessão ou PIN de pareamento inválido.");
        }

        var secretHash = tokenHasher.Hash(command.RawSecret.Trim());
        var now = clock.UtcNow;

        if (!session.TryConsume(now, secretHash))
        {
            throw new InvalidOperationException("Sessão de pareamento expirada, inválida ou já consumida.");
        }

        var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var tokenHash = tokenHasher.Hash(rawToken);

        var deviceId = Guid.NewGuid();
        var device = AuthorizedDevice.Create(
            deviceId,
            command.DeviceName,
            command.InstallationId,
            tokenHash,
            now);

        await sessionStore.UpdateSessionAsync(session, ct);
        await deviceRepository.SaveDeviceAsync(device, ct);

        return new ClaimDeviceResult(device.Id, rawToken, device.Name);
    }
}

public sealed class RevokeDeviceHandler(
    IDeviceRepository deviceRepository,
    IClock clock)
{
    public async Task<bool> HandleAsync(Guid deviceId, CancellationToken ct)
    {
        var device = await deviceRepository.FindByIdAsync(deviceId, ct);
        if (device is null)
        {
            return false;
        }

        device.Revoke(clock.UtcNow);
        await deviceRepository.UpdateDeviceAsync(device, ct);
        return true;
    }
}

public sealed class ListDevicesHandler(IDeviceRepository deviceRepository)
{
    public Task<IReadOnlyList<AuthorizedDevice>> HandleAsync(CancellationToken ct)
    {
        return deviceRepository.ListDevicesAsync(ct);
    }
}
