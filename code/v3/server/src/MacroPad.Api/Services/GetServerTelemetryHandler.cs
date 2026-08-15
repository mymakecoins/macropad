using MacroPad.Application.Abstractions;
using MacroPad.Application.Maintenance;
using MacroPad.Application.Telemetry;
using MacroPad.Infrastructure.Execution;
using MacroPad.Infrastructure.Platform;

namespace MacroPad.Api.Services;

public sealed class GetServerTelemetryHandler(
    ILinuxSessionDetector sessionDetector,
    IExecutionQueue executionQueue,
    IDeviceRepository deviceRepository,
    DataRetentionOptions retentionOptions,
    IClock clock,
    DateTimeOffset serverStartTime)
{
    public async Task<ServerHealthTelemetry> GetTelemetryAsync(CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var uptimeSeconds = Math.Max(0, Math.Round((now - serverStartTime).TotalSeconds, 2));

        var sessionTypeEnum = sessionDetector.DetectSessionType();
        var sessionType = sessionTypeEnum.ToString();
        var isSessionActive = sessionTypeEnum != LinuxSessionType.Unknown;
        var session = new SessionTelemetry(sessionType, isSessionActive);

        var queueDepth = executionQueue.Count;
        var isQueueFull = (executionQueue as BoundedSerialExecutionQueue)?.IsFull ?? false;
        var queue = new QueueTelemetry(queueDepth, isQueueFull);

        bool canConnect;
        int deviceCount;
        string status;

        try
        {
            var devices = await deviceRepository.ListDevicesAsync(ct);
            canConnect = true;
            deviceCount = devices.Count;
            status = "ok";
        }
        catch
        {
            canConnect = false;
            deviceCount = 0;
            status = "unhealthy";
        }

        var database = new DatabaseTelemetry(canConnect, deviceCount);

        var retention = new RetentionTelemetry(
            retentionOptions.Enabled,
            retentionOptions.ExecutionRetentionHours,
            retentionOptions.AuditLogRetentionDays
        );

        return new ServerHealthTelemetry(
            status,
            "macropad-v3-server",
            "3.0.0",
            now,
            uptimeSeconds,
            session,
            queue,
            database,
            retention
        );
    }
}
