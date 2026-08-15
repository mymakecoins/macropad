using MacroPad.Application.Configuration;
using MacroPad.Application.Execution;
using MacroPad.Application.Maintenance;
using MacroPad.Domain.Configuration;

namespace MacroPad.Application.Abstractions;

public interface IMacroRepository
{
    Task<MacroSnapshot?> GetSnapshotAsync(Guid macroId, CancellationToken ct);
}

public interface IExecutionRepository
{
    Task<ExecutionRecord?> FindByDeviceAndRequestAsync(Guid deviceId, Guid requestId, CancellationToken ct);

    Task InsertAcceptedAsync(ExecutionRecord record, CancellationToken ct);

    Task UpdateAsync(ExecutionRecord record, CancellationToken ct);

    Task<IReadOnlyList<ExecutionRecord>> FindNonTerminalAsync(CancellationToken ct);

    Task<int> PurgeExecutionsOlderThanAsync(DateTimeOffset cutoff, CancellationToken ct);
}

public interface IAuditRepository
{
    Task LogAsync(AuditRecord record, CancellationToken ct);

    Task<int> PurgeLogsOlderThanAsync(DateTimeOffset cutoff, CancellationToken ct);

    Task<IReadOnlyList<AuditRecord>> GetRecentLogsAsync(int count, CancellationToken ct);
}

public interface IConfigurationRepository
{
    Task<ConfigurationRecord> CreateAsync(MacroPadConfiguration configuration, CancellationToken ct);

    Task<IReadOnlyList<ConfigurationRecord>> ListAsync(CancellationToken ct);

    Task<ConfigurationRecord?> FindByIdAsync(Guid configurationId, CancellationToken ct);

    Task UpdateAsync(ConfigurationRecord record, CancellationToken ct);

    Task<bool> DeleteAsync(Guid configurationId, CancellationToken ct);
}

