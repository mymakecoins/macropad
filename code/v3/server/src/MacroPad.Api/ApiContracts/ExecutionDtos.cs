using MacroPad.Application.Execution;

namespace MacroPad.Api.ApiContracts;

public sealed record ExecutionRequestDto(Guid MacroId, Guid RequestId);

public sealed record ExecutionDto(
    Guid DeviceId,
    Guid RequestId,
    Guid MacroId,
    string Status,
    DateTimeOffset AcceptedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    string? ErrorCode,
    TimeSpan? Duration)
{
    public static ExecutionDto FromRecord(ExecutionRecord record) => new(
        record.DeviceId, record.RequestId, record.MacroId, record.Status.ToString(),
        record.AcceptedAt, record.StartedAt, record.CompletedAt, record.ErrorCode, record.Duration);
}
