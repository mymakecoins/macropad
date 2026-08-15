using System.IO;
using System.Net;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Maintenance;
using MacroPad.Application.Security;
using MacroPad.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MacroPad.IntegrationTests;

public sealed class RateLimitingIntegrationTests
{
    [Fact]
    public async Task RateLimiting_Exceeding_Pairing_Limit_Returns_429_And_RetryAfter_Header()
    {
        var options = new RateLimitingOptions
        {
            PairingLimitPerMinute = 2,
            WindowSeconds = 60,
            Enabled = true
        };
        var clock = new FixedClock(DateTimeOffset.UtcNow);
        var limiter = new ClientIpRateLimiter(options, clock);
        var middleware = new ClientIpRateLimitingMiddleware(_ => Task.CompletedTask, limiter, NullLogger<ClientIpRateLimitingMiddleware>.Instance);
        var auditRepo = new MemoryAuditRepository();

        // 1st request -> Allowed
        var ctx1 = CreateContext("192.168.1.100", "/api/v1/pairing/claim");
        await middleware.InvokeAsync(ctx1, auditRepo);
        Assert.Equal(200, ctx1.Response.StatusCode);

        // 2nd request -> Allowed
        var ctx2 = CreateContext("192.168.1.100", "/api/v1/pairing/claim");
        await middleware.InvokeAsync(ctx2, auditRepo);
        Assert.Equal(200, ctx2.Response.StatusCode);

        // 3rd request -> Blocked with HTTP 429
        var ctx3 = CreateContext("192.168.1.100", "/api/v1/pairing/claim");
        await middleware.InvokeAsync(ctx3, auditRepo);
        Assert.Equal(429, ctx3.Response.StatusCode);
        Assert.True(ctx3.Response.Headers.ContainsKey("Retry-After"));

        var retryAfterValue = ctx3.Response.Headers["Retry-After"].ToString();
        Assert.True(int.TryParse(retryAfterValue, out var seconds));
        Assert.True(seconds > 0 && seconds <= 60);

        // Verify audit log recorded the rate limit violation
        var log = Assert.Single(auditRepo.LoggedRecords);
        Assert.Equal("Security", log.Category);
        Assert.Equal("RateLimitExceeded", log.Action);
    }

    private static DefaultHttpContext CreateContext(string clientIp, string path)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(clientIp);
        context.Request.Path = path;
        context.Response.Body = new MemoryStream();
        return context;
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow => utcNow;
    }

    private sealed class MemoryAuditRepository : IAuditRepository
    {
        public List<AuditRecord> LoggedRecords { get; } = [];
        public Task LogAsync(AuditRecord record, CancellationToken ct) { LoggedRecords.Add(record); return Task.CompletedTask; }
        public Task<int> PurgeLogsOlderThanAsync(DateTimeOffset cutoff, CancellationToken ct) => Task.FromResult(0);
        public Task<IReadOnlyList<AuditRecord>> GetRecentLogsAsync(int count, CancellationToken ct) => Task.FromResult<IReadOnlyList<AuditRecord>>(LoggedRecords);
    }
}
