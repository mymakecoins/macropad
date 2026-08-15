using MacroPad.Domain.Access;

namespace MacroPad.Domain.Tests;

public sealed class AuthorizedDeviceTests
{
    [Fact]
    public void Create_initializes_device_as_active()
    {
        var now = DateTimeOffset.UtcNow;
        var deviceId = Guid.NewGuid();
        var installId = Guid.NewGuid();

        var device = AuthorizedDevice.Create(deviceId, "Pixel 8", installId, "token_hash", now);

        Assert.Equal(deviceId, device.Id);
        Assert.Equal("Pixel 8", device.Name);
        Assert.Equal(installId, device.InstallationId);
        Assert.Equal("token_hash", device.TokenHash);
        Assert.Equal(now, device.CreatedAtUtc);
        Assert.Null(device.LastSeenAtUtc);
        Assert.Null(device.RevokedAtUtc);
        Assert.False(device.IsRevoked);
    }

    [Fact]
    public void Revoke_marks_device_as_revoked()
    {
        var now = DateTimeOffset.UtcNow;
        var device = AuthorizedDevice.Create(Guid.NewGuid(), "Pixel 8", Guid.NewGuid(), "token_hash", now);

        var revokeTime = now.AddMinutes(5);
        device.Revoke(revokeTime);

        Assert.True(device.IsRevoked);
        Assert.Equal(revokeTime, device.RevokedAtUtc);
    }

    [Fact]
    public void RecordActivity_updates_last_seen_timestamp()
    {
        var now = DateTimeOffset.UtcNow;
        var device = AuthorizedDevice.Create(Guid.NewGuid(), "Pixel 8", Guid.NewGuid(), "token_hash", now);

        var activityTime = now.AddMinutes(2);
        device.RecordActivity(activityTime);

        Assert.Equal(activityTime, device.LastSeenAtUtc);
    }
}
