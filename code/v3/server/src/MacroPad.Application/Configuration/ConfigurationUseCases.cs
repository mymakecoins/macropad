using MacroPad.Application.Abstractions;
using MacroPad.Domain.Configuration;

namespace MacroPad.Application.Configuration;

public sealed record ConfigurationRecord(Guid Id, MacroPadConfiguration Configuration, long Version);

public enum ConfigurationUpdateOutcome
{
    Updated,
    NotFound,
    VersionConflict
}

public sealed record ConfigurationUpdateResult(ConfigurationUpdateOutcome Outcome, ConfigurationRecord? Record);

public sealed class CreateConfigurationHandler(IConfigurationRepository repository)
{
    public Task<ConfigurationRecord> HandleAsync(MacroPadConfiguration configuration, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return repository.CreateAsync(configuration, ct);
    }
}

public sealed class ListConfigurationsHandler(IConfigurationRepository repository)
{
    public Task<IReadOnlyList<ConfigurationRecord>> HandleAsync(CancellationToken ct) => repository.ListAsync(ct);
}

public sealed class UpdateConfigurationHandler(IConfigurationRepository repository)
{
    public async Task<ConfigurationUpdateResult> HandleAsync(
        Guid configurationId,
        MacroPadConfiguration configuration,
        long expectedVersion,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var existing = await repository.FindByIdAsync(configurationId, ct);
        if (existing is null)
        {
            return new ConfigurationUpdateResult(ConfigurationUpdateOutcome.NotFound, null);
        }

        if (existing.Version != expectedVersion)
        {
            return new ConfigurationUpdateResult(ConfigurationUpdateOutcome.VersionConflict, existing);
        }

        var updated = existing with { Configuration = configuration, Version = existing.Version + 1 };
        await repository.UpdateAsync(updated, ct);
        return new ConfigurationUpdateResult(ConfigurationUpdateOutcome.Updated, updated);
    }
}

public sealed class DeleteConfigurationHandler(IConfigurationRepository repository)
{
    public Task<bool> HandleAsync(Guid configurationId, CancellationToken ct) => repository.DeleteAsync(configurationId, ct);
}
