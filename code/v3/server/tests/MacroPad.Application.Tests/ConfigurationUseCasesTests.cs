using MacroPad.Application.Abstractions;
using MacroPad.Application.Configuration;
using MacroPad.Domain.Configuration;

namespace MacroPad.Application.Tests;

public sealed class ConfigurationUseCasesTests
{
    [Fact]
    public async Task Create_handler_returns_the_created_configuration()
    {
        var repository = new FakeConfigurationRepository();
        var configuration = ValidConfiguration();
        var handler = new CreateConfigurationHandler(repository);

        var created = await handler.HandleAsync(configuration, CancellationToken.None);

        Assert.Same(configuration, created.Configuration);
        Assert.Equal(1, created.Version);
    }

    [Fact]
    public async Task List_handler_returns_repository_configurations()
    {
        var existing = new ConfigurationRecord(Guid.NewGuid(), ValidConfiguration(), 1);
        var repository = new FakeConfigurationRepository { Records = [existing] };
        var handler = new ListConfigurationsHandler(repository);

        var configurations = await handler.HandleAsync(CancellationToken.None);

        Assert.Single(configurations, existing);
    }

    [Fact]
    public async Task Update_with_an_outdated_version_returns_conflict_without_modifying_the_configuration()
    {
        var id = Guid.NewGuid();
        var existing = new ConfigurationRecord(id, ValidConfiguration(), 2);
        var repository = new FakeConfigurationRepository { Records = [existing] };
        var handler = new UpdateConfigurationHandler(repository);

        var result = await handler.HandleAsync(id, ValidConfiguration(), 1, CancellationToken.None);

        Assert.Equal(ConfigurationUpdateOutcome.VersionConflict, result.Outcome);
        Assert.Same(existing, result.Record);
        Assert.Null(repository.UpdatedRecord);
    }

    [Fact]
    public async Task Update_with_the_current_version_persists_the_next_version()
    {
        var id = Guid.NewGuid();
        var existing = new ConfigurationRecord(id, ValidConfiguration(), 2);
        var replacement = ValidConfiguration();
        var repository = new FakeConfigurationRepository { Records = [existing] };
        var handler = new UpdateConfigurationHandler(repository);

        var result = await handler.HandleAsync(id, replacement, 2, CancellationToken.None);

        Assert.Equal(ConfigurationUpdateOutcome.Updated, result.Outcome);
        Assert.NotNull(repository.UpdatedRecord);
        Assert.Equal(3, repository.UpdatedRecord.Version);
        Assert.Same(replacement, repository.UpdatedRecord.Configuration);
    }

    [Fact]
    public async Task Delete_handler_removes_an_existing_configuration()
    {
        var id = Guid.NewGuid();
        var repository = new FakeConfigurationRepository
        {
            Records = [new ConfigurationRecord(id, ValidConfiguration(), 1)]
        };
        var handler = new DeleteConfigurationHandler(repository);

        var deleted = await handler.HandleAsync(id, CancellationToken.None);

        Assert.True(deleted);
        Assert.Empty(repository.Records);
    }

    private static MacroPadConfiguration ValidConfiguration() =>
        new([new MacroPage([new MacroButton([])])]);

    private sealed class FakeConfigurationRepository : IConfigurationRepository
    {
        public List<ConfigurationRecord> Records { get; init; } = [];

        public ConfigurationRecord? UpdatedRecord { get; private set; }

        public Task<ConfigurationRecord> CreateAsync(MacroPadConfiguration configuration, CancellationToken ct)
        {
            var record = new ConfigurationRecord(Guid.NewGuid(), configuration, 1);
            Records.Add(record);
            return Task.FromResult(record);
        }

        public Task<IReadOnlyList<ConfigurationRecord>> ListAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ConfigurationRecord>>(Records);

        public Task<ConfigurationRecord?> FindByIdAsync(Guid configurationId, CancellationToken ct) =>
            Task.FromResult(Records.SingleOrDefault(record => record.Id == configurationId));

        public Task UpdateAsync(ConfigurationRecord record, CancellationToken ct)
        {
            UpdatedRecord = record;
            var index = Records.FindIndex(existing => existing.Id == record.Id);
            Records[index] = record;
            return Task.CompletedTask;
        }

        public Task<bool> DeleteAsync(Guid configurationId, CancellationToken ct)
        {
            var record = Records.SingleOrDefault(existing => existing.Id == configurationId);
            return Task.FromResult(record is not null && Records.Remove(record));
        }
    }
}
