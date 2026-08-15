namespace MacroPad.Application.Telemetry;

public sealed record SessionTelemetry(
    string SessionType,
    bool IsSessionActive
);

public sealed record QueueTelemetry(
    int CurrentDepth,
    bool IsFull
);

public sealed record DatabaseTelemetry(
    bool CanConnect,
    int RegisteredDevicesCount
);

public sealed record RetentionTelemetry(
    bool Enabled,
    int ExecutionRetentionHours,
    int AuditLogRetentionDays
);

public sealed record ServerHealthTelemetry(
    string Status,
    string Service,
    string Version,
    DateTimeOffset Timestamp,
    double UptimeSeconds,
    SessionTelemetry Session,
    QueueTelemetry Queue,
    DatabaseTelemetry Database,
    RetentionTelemetry DataRetention
);
