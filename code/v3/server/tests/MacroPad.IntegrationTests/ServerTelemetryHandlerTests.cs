using MacroPad.Api.Services;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Maintenance;
using MacroPad.Application.Telemetry;
using MacroPad.Domain.Access;
using MacroPad.Infrastructure.Execution;
using MacroPad.Infrastructure.Platform;
using Xunit;

namespace MacroPad.IntegrationTests;

public class ServerTelemetryHandlerTests
{
    [Fact]
    public async Task GetTelemetryAsync_Returns_Complete_Telemetry_Details()
    {
        // Arrange
        var startTime = new DateTimeOffset(2026, 8, 15, 10, 0, 0, TimeSpan.Zero);
        var now = new DateTimeOffset(2026, 8, 15, 10, 0, 30, TimeSpan.Zero);
        var clock = new FixedClock(now);
        var sessionDetector = new FakeSessionDetector(LinuxSessionType.X11);
        var queue = new BoundedSerialExecutionQueue(50);
        var deviceRepo = new FakeDeviceRepository([AuthorizedDevice.Create(Guid.NewGuid(), "Pixel 8", Guid.NewGuid(), "hash", now)]);
        var retention = new DataRetentionOptions { Enabled = true, ExecutionRetentionHours = 24, AuditLogRetentionDays = 30 };

        var handler = new GetServerTelemetryHandler(sessionDetector, queue, deviceRepo, retention, clock, startTime);

        // Act
        var telemetry = await handler.GetTelemetryAsync(CancellationToken.None);

        // Assert
        Assert.Equal("ok", telemetry.Status);
        Assert.Equal("macropad-v3-server", telemetry.Service);
        Assert.Equal("3.0.0", telemetry.Version);
        Assert.Equal(now, telemetry.Timestamp);
        Assert.Equal(30.0, telemetry.UptimeSeconds);

        Assert.Equal("X11", telemetry.Session.SessionType);
        Assert.True(telemetry.Session.IsSessionActive);

        Assert.Equal(0, telemetry.Queue.CurrentDepth);
        Assert.False(telemetry.Queue.IsFull);

        Assert.True(telemetry.Database.CanConnect);
        Assert.Equal(1, telemetry.Database.RegisteredDevicesCount);

        Assert.True(telemetry.DataRetention.Enabled);
        Assert.Equal(24, telemetry.DataRetention.ExecutionRetentionHours);
        Assert.Equal(30, telemetry.DataRetention.AuditLogRetentionDays);
    }

    [Fact]
    public async Task GetTelemetryAsync_When_Database_Fails_Returns_Unhealthy_Status()
    {
        // Arrange
        var clock = new FixedClock(DateTimeOffset.UtcNow);
        var handler = new GetServerTelemetryHandler(
            new FakeSessionDetector(LinuxSessionType.Unknown),
            new BoundedSerialExecutionQueue(10),
            new FailingDeviceRepository(),
            new DataRetentionOptions(),
            clock,
            DateTimeOffset.UtcNow);

        // Act
        var telemetry = await handler.GetTelemetryAsync(CancellationToken.None);

        // Assert
        Assert.Equal("unhealthy", telemetry.Status);
        Assert.False(telemetry.Database.CanConnect);
        Assert.Equal(0, telemetry.Database.RegisteredDevicesCount);
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow => utcNow;
    }

    private sealed class FakeSessionDetector(LinuxSessionType type) : ILinuxSessionDetector
    {
        public LinuxSessionType DetectSessionType() => type;
    }

    private sealed class FakeDeviceRepository(List<AuthorizedDevice> devices) : IDeviceRepository
    {
        public Task SaveDeviceAsync(AuthorizedDevice device, CancellationToken ct) => Task.CompletedTask;
        public Task<AuthorizedDevice?> FindByIdAsync(Guid deviceId, CancellationToken ct) => Task.FromResult(devices.FirstOrDefault(d => d.Id == deviceId));
        public Task<AuthorizedDevice?> FindByTokenHashAsync(string tokenHash, CancellationToken ct) => Task.FromResult(devices.FirstOrDefault(d => d.TokenHash == tokenHash));
        public Task<IReadOnlyList<AuthorizedDevice>> ListDevicesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AuthorizedDevice>>(devices);
        public Task UpdateDeviceAsync(AuthorizedDevice device, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FailingDeviceRepository : IDeviceRepository
    {
        public Task SaveDeviceAsync(AuthorizedDevice device, CancellationToken ct) => throw new InvalidOperationException("DB offline");
        public Task<AuthorizedDevice?> FindByIdAsync(Guid deviceId, CancellationToken ct) => throw new InvalidOperationException("DB offline");
        public Task<AuthorizedDevice?> FindByTokenHashAsync(string tokenHash, CancellationToken ct) => throw new InvalidOperationException("DB offline");
        public Task<IReadOnlyList<AuthorizedDevice>> ListDevicesAsync(CancellationToken ct) => throw new InvalidOperationException("DB offline");
        public Task UpdateDeviceAsync(AuthorizedDevice device, CancellationToken ct) => throw new InvalidOperationException("DB offline");
    }
}
