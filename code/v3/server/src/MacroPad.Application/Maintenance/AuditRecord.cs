namespace MacroPad.Application.Maintenance;

public sealed record AuditRecord(
    Guid Id,
    DateTimeOffset Timestamp,
    string Category,
    string Action,
    string Detail,
    Guid? DeviceId = null
);
