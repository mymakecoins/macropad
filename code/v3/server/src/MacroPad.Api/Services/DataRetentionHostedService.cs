using MacroPad.Application.Maintenance;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MacroPad.Api.Services;

public sealed class DataRetentionHostedService(
    IServiceProvider serviceProvider,
    IOptions<DataRetentionOptions> options,
    ILogger<DataRetentionHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var retentionOptions = options.Value;
        if (!retentionOptions.Enabled)
        {
            logger.LogInformation("Data retention background service is disabled.");
            return;
        }

        logger.LogInformation(
            "Data retention background service started. Interval: {IntervalMinutes} minutes.",
            retentionOptions.CleanupIntervalMinutes);

        try
        {
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = serviceProvider.CreateScope();
                var handler = scope.ServiceProvider.GetRequiredService<PurgeExpiredDataHandler>();
                var result = await handler.ExecuteAsync(stoppingToken);

                if (result.ExecutionsPurgedCount > 0 || result.AuditLogsPurgedCount > 0)
                {
                    logger.LogInformation(
                        "Data retention cycle completed. Purged {Executions} executions and {AuditLogs} audit records.",
                        result.ExecutionsPurgedCount, result.AuditLogsPurgedCount);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An error occurred during data retention execution cycle.");
            }

            try
            {
                var delayMinutes = Math.Max(1, retentionOptions.CleanupIntervalMinutes);
                await Task.Delay(TimeSpan.FromMinutes(delayMinutes), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        logger.LogInformation("Data retention background service stopped.");
    }
}
