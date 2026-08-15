using MacroPad.Application.Abstractions;
using MacroPad.Application.Access;
using MacroPad.Application.Execution;
using MacroPad.Domain.Access;

namespace MacroPad.Application.Tests;

public sealed class PairingUseCasesTests
{
    private readonly InMemoryPairingStore _pairingStore = new();
    private readonly InMemoryDeviceStore _deviceStore = new();
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 8, 14, 12, 0, 0, TimeSpan.Zero));
    private readonly ITokenHasher _tokenHasher = new TestTokenHasher();

    [Fact]
    public async Task CreatePairingSession_generates_valid_session_with_pin_and_secret()
    {
        var handler = new CreatePairingSessionHandler(_pairingStore, _clock, _tokenHasher);

        var result = await handler.HandleAsync("test_cert_fingerprint", CancellationToken.None);

        Assert.NotEqual(Guid.Empty, result.SessionId);
        Assert.Equal(6, result.Pin.Length);
        Assert.False(string.IsNullOrWhiteSpace(result.RawSecret));
        Assert.Equal("test_cert_fingerprint", result.CertificateFingerprint);
        Assert.Equal(_clock.UtcNow.AddSeconds(120), result.ExpiresAtUtc);

        var stored = await _pairingStore.GetActiveSessionAsync(result.SessionId, CancellationToken.None);
        Assert.NotNull(stored);
        Assert.Equal(result.Pin, stored.Pin);
    }

    [Fact]
    public async Task ClaimDevice_successfully_creates_authorized_device_when_credentials_match()
    {
        var createHandler = new CreatePairingSessionHandler(_pairingStore, _clock, _tokenHasher);
        var session = await createHandler.HandleAsync("cert_hash", CancellationToken.None);

        var claimHandler = new ClaimDeviceHandler(_pairingStore, _deviceStore, _clock, _tokenHasher);
        var claimCommand = new ClaimDeviceCommand(session.SessionId, session.Pin, session.RawSecret, "Pixel 8", Guid.NewGuid());

        var claimResult = await claimHandler.HandleAsync(claimCommand, CancellationToken.None);

        Assert.NotNull(claimResult);
        Assert.NotEqual(Guid.Empty, claimResult.DeviceId);
        Assert.False(string.IsNullOrWhiteSpace(claimResult.RawBearerToken));
        Assert.Equal("Pixel 8", claimResult.DeviceName);

        var storedDevice = await _deviceStore.FindByIdAsync(claimResult.DeviceId, CancellationToken.None);
        Assert.NotNull(storedDevice);
        Assert.Equal("Pixel 8", storedDevice.Name);
        Assert.False(storedDevice.IsRevoked);

        // Verify session consumed
        var sessionAfter = await _pairingStore.GetActiveSessionAsync(session.SessionId, CancellationToken.None);
        Assert.NotNull(sessionAfter);
        Assert.True(sessionAfter.IsConsumed);
    }

    [Fact]
    public async Task ClaimDevice_fails_when_pin_or_secret_is_invalid()
    {
        var createHandler = new CreatePairingSessionHandler(_pairingStore, _clock, _tokenHasher);
        var session = await createHandler.HandleAsync("cert_hash", CancellationToken.None);

        var claimHandler = new ClaimDeviceHandler(_pairingStore, _deviceStore, _clock, _tokenHasher);

        // Wrong PIN
        var wrongPinCommand = new ClaimDeviceCommand(session.SessionId, "000000", session.RawSecret, "Pixel 8", Guid.NewGuid());
        await Assert.ThrowsAsync<InvalidOperationException>(() => claimHandler.HandleAsync(wrongPinCommand, CancellationToken.None));

        // Wrong secret
        var wrongSecretCommand = new ClaimDeviceCommand(session.SessionId, session.Pin, "wrong_secret", "Pixel 8", Guid.NewGuid());
        await Assert.ThrowsAsync<InvalidOperationException>(() => claimHandler.HandleAsync(wrongSecretCommand, CancellationToken.None));
    }

    [Fact]
    public async Task RevokeDevice_marks_device_as_revoked()
    {
        var createHandler = new CreatePairingSessionHandler(_pairingStore, _clock, _tokenHasher);
        var session = await createHandler.HandleAsync("cert_hash", CancellationToken.None);

        var claimHandler = new ClaimDeviceHandler(_pairingStore, _deviceStore, _clock, _tokenHasher);
        var claimCommand = new ClaimDeviceCommand(session.SessionId, session.Pin, session.RawSecret, "Pixel 8", Guid.NewGuid());
        var claimResult = await claimHandler.HandleAsync(claimCommand, CancellationToken.None);

        var revokeHandler = new RevokeDeviceHandler(_deviceStore, _clock);
        var revoked = await revokeHandler.HandleAsync(claimResult.DeviceId, CancellationToken.None);

        Assert.True(revoked);

        var device = await _deviceStore.FindByIdAsync(claimResult.DeviceId, CancellationToken.None);
        Assert.NotNull(device);
        Assert.True(device.IsRevoked);
    }

    private sealed class InMemoryPairingStore : IPairingSessionStore
    {
        private readonly Dictionary<Guid, PairingSession> _sessions = [];

        public Task SaveSessionAsync(PairingSession session, CancellationToken ct)
        {
            _sessions[session.Id] = session;
            return Task.CompletedTask;
        }

        public Task<PairingSession?> GetActiveSessionAsync(Guid sessionId, CancellationToken ct)
        {
            _sessions.TryGetValue(sessionId, out var session);
            return Task.FromResult(session);
        }

        public Task UpdateSessionAsync(PairingSession session, CancellationToken ct)
        {
            _sessions[session.Id] = session;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryDeviceStore : IDeviceRepository, IDeviceTokenStore
    {
        private readonly Dictionary<Guid, AuthorizedDevice> _devices = [];

        public Task SaveDeviceAsync(AuthorizedDevice device, CancellationToken ct)
        {
            _devices[device.Id] = device;
            return Task.CompletedTask;
        }

        public Task<AuthorizedDevice?> FindByIdAsync(Guid deviceId, CancellationToken ct)
        {
            _devices.TryGetValue(deviceId, out var dev);
            return Task.FromResult(dev);
        }

        public Task<AuthorizedDevice?> FindByTokenHashAsync(string tokenHash, CancellationToken ct)
        {
            var dev = _devices.Values.FirstOrDefault(d => d.TokenHash == tokenHash && !d.IsRevoked);
            return Task.FromResult(dev);
        }

        public Task<IReadOnlyList<AuthorizedDevice>> ListDevicesAsync(CancellationToken ct)
        {
            return Task.FromResult<IReadOnlyList<AuthorizedDevice>>(_devices.Values.ToList());
        }

        public Task UpdateDeviceAsync(AuthorizedDevice device, CancellationToken ct)
        {
            _devices[device.Id] = device;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;
    }

    private sealed class TestTokenHasher : ITokenHasher
    {
        public string Hash(string rawToken) => $"hash_{rawToken}";
    }
}
