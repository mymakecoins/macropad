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

public sealed class RateLimitingGauntletTests
{
    [Fact]
    public async Task Gauntlet_Burst_Spike_Parallel_Requests_Enforces_Limit_Strictly()
    {
        var options = new RateLimitingOptions
        {
            PairingLimitPerMinute = 5,
            WindowSeconds = 60,
            Enabled = true
        };
        var clock = new FixedClock(DateTimeOffset.UtcNow);
        var limiter = new ClientIpRateLimiter(options, clock);
        var middleware = new ClientIpRateLimitingMiddleware(_ => Task.CompletedTask, limiter, NullLogger<ClientIpRateLimitingMiddleware>.Instance);
        var auditRepo = new MemoryAuditRepository();

        var tasks = Enumerable.Range(0, 20).Select(async _ =>
        {
            var ctx = CreateContext("203.0.113.195", "/api/v1/pairing/claim");
            await middleware.InvokeAsync(ctx, auditRepo);
            return ctx.Response.StatusCode;
        }).ToArray();

        var statusCodes = await Task.WhenAll(tasks);
        var allowedCount = statusCodes.Count(code => code == 200);
        var blockedCount = statusCodes.Count(code => code == 429);

        Assert.Equal(5, allowedCount);
        Assert.Equal(15, blockedCount);
        Assert.Equal(15, auditRepo.LoggedRecords.Count);
    }

    [Fact]
    public async Task Gauntlet_IP_Isolation_Allows_Distinct_IPs_Independent_Quotas()
    {
        var options = new RateLimitingOptions
        {
            PairingLimitPerMinute = 5,
            WindowSeconds = 60,
            Enabled = true
        };
        var clock = new FixedClock(DateTimeOffset.UtcNow);
        var limiter = new ClientIpRateLimiter(options, clock);
        var middleware = new ClientIpRateLimitingMiddleware(_ => Task.CompletedTask, limiter, NullLogger<ClientIpRateLimitingMiddleware>.Instance);
        var auditRepo = new MemoryAuditRepository();

        // IP 1 consumes its full quota (5 reqs)
        for (int i = 0; i < 5; i++)
        {
            var ctx = CreateContext("198.51.100.10", "/api/v1/pairing/claim");
            await middleware.InvokeAsync(ctx, auditRepo);
            Assert.Equal(200, ctx.Response.StatusCode);
        }

        // IP 1 6th request is blocked
        var blockedCtx = CreateContext("198.51.100.10", "/api/v1/pairing/claim");
        await middleware.InvokeAsync(blockedCtx, auditRepo);
        Assert.Equal(429, blockedCtx.Response.StatusCode);

        // IP 2 is fresh and should be allowed
        var allowedCtx = CreateContext("198.51.100.20", "/api/v1/pairing/claim");
        await middleware.InvokeAsync(allowedCtx, auditRepo);
        Assert.Equal(200, allowedCtx.Response.StatusCode);
    }

    [Fact]
    public async Task Gauntlet_X_Forwarded_For_Header_Is_Respected_For_Client_IP()
    {
        var options = new RateLimitingOptions { PairingLimitPerMinute = 1, WindowSeconds = 60, Enabled = true };
        var clock = new FixedClock(DateTimeOffset.UtcNow);
        var limiter = new ClientIpRateLimiter(options, clock);
        var middleware = new ClientIpRateLimitingMiddleware(_ => Task.CompletedTask, limiter, NullLogger<ClientIpRateLimitingMiddleware>.Instance);
        var auditRepo = new MemoryAuditRepository();

        var ctx1 = CreateContext("127.0.0.1", "/api/v1/pairing/claim");
        ctx1.Request.Headers["X-Forwarded-For"] = "198.51.100.99, 10.0.0.1";
        await middleware.InvokeAsync(ctx1, auditRepo);
        Assert.Equal(200, ctx1.Response.StatusCode);

        var ctx2 = CreateContext("127.0.0.1", "/api/v1/pairing/claim");
        ctx2.Request.Headers["X-Forwarded-For"] = "198.51.100.99, 10.0.0.1";
        await middleware.InvokeAsync(ctx2, auditRepo);
        Assert.Equal(429, ctx2.Response.StatusCode);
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
