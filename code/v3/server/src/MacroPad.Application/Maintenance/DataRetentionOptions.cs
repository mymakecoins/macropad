namespace MacroPad.Application.Maintenance;

public sealed class DataRetentionOptions
{
    public bool Enabled { get; set; } = true;
    public int ExecutionRetentionHours { get; set; } = 24;
    public int AuditLogRetentionDays { get; set; } = 30;
    public int CleanupIntervalMinutes { get; set; } = 60;
}
