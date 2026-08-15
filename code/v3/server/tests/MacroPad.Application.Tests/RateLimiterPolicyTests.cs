using MacroPad.Application.Security;
using Xunit;

namespace MacroPad.Application.Tests;

public class RateLimiterPolicyTests
{
    [Fact]
    public void RateLimiter_Allows_Requests_Within_Limit()
    {
        // Arrange
        var options = new RateLimitingOptions
        {
            PairingLimitPerMinute = 5,
            GeneralLimitPerMinute = 60,
            WindowSeconds = 60,
            Enabled = true
        };
        var clock = new TestClock(new DateTimeOffset(2026, 8, 15, 12, 0, 0, TimeSpan.Zero));
        var limiter = new ClientIpRateLimiter(options, clock);

        // Act & Assert
        for (int i = 0; i < 5; i++)
        {
            var isAllowed = limiter.IsAllowed("192.168.1.50", "/api/v1/pairing/claim", out var retryAfter);
            Assert.True(isAllowed, $"Request {i + 1} should be allowed.");
            Assert.Equal(0, retryAfter);
        }
    }

    [Fact]
    public void RateLimiter_Blocks_Requests_Exceeding_Limit_And_Returns_RetryAfter()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 8, 15, 12, 0, 0, TimeSpan.Zero);
        var options = new RateLimitingOptions
        {
            PairingLimitPerMinute = 3,
            WindowSeconds = 60,
            Enabled = true
        };
        var clock = new TestClock(now);
        var limiter = new ClientIpRateLimiter(options, clock);

        // Consume all 3 allowed requests
        for (int i = 0; i < 3; i++)
        {
            Assert.True(limiter.IsAllowed("192.168.1.50", "/api/v1/pairing/claim", out _));
        }

        // Act - 4th request should be blocked
        var isAllowed = limiter.IsAllowed("192.168.1.50", "/api/v1/pairing/claim", out var retryAfter);

        // Assert
        Assert.False(isAllowed);
        Assert.True(retryAfter > 0 && retryAfter <= 60);
    }

    [Fact]
    public void RateLimiter_Resets_After_Window_Expires()
    {
        // Arrange
        var start = new DateTimeOffset(2026, 8, 15, 12, 0, 0, TimeSpan.Zero);
        var clock = new TestClock(start);
        var options = new RateLimitingOptions
        {
            PairingLimitPerMinute = 2,
            WindowSeconds = 30,
            Enabled = true
        };
        var limiter = new ClientIpRateLimiter(options, clock);

        Assert.True(limiter.IsAllowed("10.0.0.1", "/api/v1/pairing/claim", out _));
        Assert.True(limiter.IsAllowed("10.0.0.1", "/api/v1/pairing/claim", out _));
        Assert.False(limiter.IsAllowed("10.0.0.1", "/api/v1/pairing/claim", out _));

        // Advance time past 30s window
        clock.SetNow(start.AddSeconds(31));

        // Should be allowed again
        Assert.True(limiter.IsAllowed("10.0.0.1", "/api/v1/pairing/claim", out _));
    }

    [Fact]
    public void RateLimiter_Isolate_Limits_Between_Different_IPs()
    {
        // Arrange
        var options = new RateLimitingOptions
        {
            PairingLimitPerMinute = 1,
            Enabled = true
        };
        var clock = new TestClock(DateTimeOffset.UtcNow);
        var limiter = new ClientIpRateLimiter(options, clock);

        // Consume IP A
        Assert.True(limiter.IsAllowed("192.168.1.1", "/api/v1/pairing/claim", out _));
        Assert.False(limiter.IsAllowed("192.168.1.1", "/api/v1/pairing/claim", out _));

        // IP B should still be allowed
        Assert.True(limiter.IsAllowed("192.168.1.2", "/api/v1/pairing/claim", out _));
    }

    private sealed class TestClock(DateTimeOffset initialNow) : MacroPad.Application.Abstractions.IClock
    {
        private DateTimeOffset _now = initialNow;
        public DateTimeOffset UtcNow => _now;
        public void SetNow(DateTimeOffset newNow) => _now = newNow;
    }
}
