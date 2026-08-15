using MacroPad.Domain.Access;

namespace MacroPad.Domain.Tests;

public sealed class PairingSessionTests
{
    [Fact]
    public void Create_initializes_session_with_120_seconds_validity()
    {
        var now = DateTimeOffset.UtcNow;
        var session = PairingSession.Create(Guid.NewGuid(), "123456", "hashed_secret", "cert_fingerprint", now);

        Assert.Equal("123456", session.Pin);
        Assert.Equal("hashed_secret", session.SecretHash);
        Assert.Equal("cert_fingerprint", session.CertificateFingerprint);
        Assert.Equal(now, session.CreatedAtUtc);
        Assert.Equal(now.AddSeconds(120), session.ExpiresAtUtc);
        Assert.False(session.IsConsumed);
        Assert.False(session.IsExpired(now.AddSeconds(119)));
        Assert.True(session.IsExpired(now.AddSeconds(121)));
    }

    [Fact]
    public void Consume_marks_session_as_consumed_when_valid()
    {
        var now = DateTimeOffset.UtcNow;
        var session = PairingSession.Create(Guid.NewGuid(), "123456", "hashed_secret", "cert_fingerprint", now);

        var consumed = session.TryConsume(now.AddSeconds(10), "hashed_secret");

        Assert.True(consumed);
        Assert.True(session.IsConsumed);
        Assert.Equal(now.AddSeconds(10), session.ConsumedAtUtc);
    }

    [Fact]
    public void Consume_fails_when_expired_or_already_consumed_or_wrong_secret()
    {
        var now = DateTimeOffset.UtcNow;
        var session = PairingSession.Create(Guid.NewGuid(), "123456", "hashed_secret", "cert_fingerprint", now);

        // Wrong secret
        Assert.False(session.TryConsume(now.AddSeconds(10), "wrong_secret"));
        Assert.False(session.IsConsumed);

        // Expired
        Assert.False(session.TryConsume(now.AddSeconds(130), "hashed_secret"));
        Assert.False(session.IsConsumed);

        // Valid consumption
        Assert.True(session.TryConsume(now.AddSeconds(10), "hashed_secret"));
        Assert.True(session.IsConsumed);

        // Already consumed (anti-replay)
        Assert.False(session.TryConsume(now.AddSeconds(15), "hashed_secret"));
    }
}
