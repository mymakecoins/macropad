using System.Collections.Concurrent;
using MacroPad.Application.Abstractions;

namespace MacroPad.Application.Security;

public sealed class ClientIpRateLimiter(RateLimitingOptions options, IClock clock)
{
    private readonly ConcurrentDictionary<string, List<DateTimeOffset>> _requestTracker = new();
    private readonly object _lock = new();

    public bool IsAllowed(string clientIp, string requestPath, out int retryAfterSeconds)
    {
        retryAfterSeconds = 0;
        if (!options.Enabled)
        {
            return true;
        }

        var isPairingRoute = requestPath.StartsWith("/api/v1/pairing", StringComparison.OrdinalIgnoreCase);
        var limit = isPairingRoute ? options.PairingLimitPerMinute : options.GeneralLimitPerMinute;
        var category = isPairingRoute ? "pairing" : "general";
        var key = $"{clientIp}:{category}";
        var now = clock.UtcNow;
        var windowStart = now.AddSeconds(-options.WindowSeconds);

        lock (_lock)
        {
            var timestamps = _requestTracker.GetOrAdd(key, _ => []);
            
            // Remove timestamps outside the sliding window
            timestamps.RemoveAll(t => t < windowStart);

            if (timestamps.Count < limit)
            {
                timestamps.Add(now);
                return true;
            }

            var oldestInWindow = timestamps.Count > 0 ? timestamps[0] : now;
            var secondsUntilExpiry = (oldestInWindow.AddSeconds(options.WindowSeconds) - now).TotalSeconds;
            retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(secondsUntilExpiry));
            return false;
        }
    }
}
