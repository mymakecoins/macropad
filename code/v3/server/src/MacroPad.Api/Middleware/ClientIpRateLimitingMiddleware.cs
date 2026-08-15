using System.Text.Json;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Maintenance;
using MacroPad.Application.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace MacroPad.Api.Middleware;

public sealed class ClientIpRateLimitingMiddleware(
    RequestDelegate next,
    ClientIpRateLimiter rateLimiter,
    ILogger<ClientIpRateLimitingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, IAuditRepository auditRepository)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        if (path.StartsWith("/api/v1/", StringComparison.OrdinalIgnoreCase))
        {
            var ip = GetClientIp(context);
            if (!rateLimiter.IsAllowed(ip, path, out var retryAfterSeconds))
            {
                logger.LogWarning("Rate limit exceeded for IP {ClientIp} on path {Path}", ip, path);

                try
                {
                    await auditRepository.LogAsync(new AuditRecord(
                        Guid.NewGuid(),
                        DateTimeOffset.UtcNow,
                        "Security",
                        "RateLimitExceeded",
                        $"Client IP {ip} exceeded rate limit on {path}"
                    ), context.RequestAborted);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to log rate limit audit record");
                }

                context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.Response.Headers["Retry-After"] = retryAfterSeconds.ToString();
                context.Response.ContentType = "application/json";

                var problem = new
                {
                    type = "https://tools.ietf.org/html/rfc6585#section-4",
                    title = "Too Many Requests",
                    status = 429,
                    detail = $"Rate limit exceeded. Please retry after {retryAfterSeconds} seconds."
                };

                await context.Response.WriteAsync(JsonSerializer.Serialize(problem), context.RequestAborted);
                return;
            }
        }

        await next(context);
    }

    private static string GetClientIp(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue("X-Forwarded-For", out var forwardedFor) && !string.IsNullOrWhiteSpace(forwardedFor))
        {
            var firstIp = forwardedFor.ToString().Split(',')[0].Trim();
            if (!string.IsNullOrEmpty(firstIp))
            {
                return firstIp;
            }
        }

        return context.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
    }
}
