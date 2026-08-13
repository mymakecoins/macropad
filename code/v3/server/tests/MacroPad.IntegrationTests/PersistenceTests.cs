using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MacroPad.Domain.Configuration;
using MacroPad.Infrastructure.Persistence;
using MacroPad.Infrastructure.Security;

namespace MacroPad.IntegrationTests;

public sealed class PersistenceTests
{
    [Fact]
    public async Task Sqlite_connection_enables_operational_pragmas()
    {
        await using var connection = await OpenConnectionAsync();
        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        var pragmas = await ReadPragmasAsync(connection);

        Assert.Equal(1L, pragmas.ForeignKeys);
        Assert.Equal("wal", pragmas.JournalMode);
        Assert.True(pragmas.BusyTimeout > 0);
    }

    [Fact]
    public async Task Configuration_round_trip_preserves_utc_version_and_positions()
    {
        await using var connection = await OpenConnectionAsync();
        await using var context = CreateContext(connection);
        await context.Database.MigrateAsync();

        var repository = new ConfigurationRepository(context);
        var configuration = new MacroPadConfiguration([
            new MacroPage([
                new MacroButton([new MacroAction(MacroActionTypes.Text)])
            ])
        ]);

        var created = await repository.CreateAsync(configuration, CancellationToken.None);
        var loaded = await repository.FindByIdAsync(created.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal(1L, loaded.Version);
        Assert.Single(loaded.Configuration.Pages);
        Assert.Single(loaded.Configuration.Pages[0].Buttons);
        Assert.Equal(DateTimeKind.Utc, (await context.Configurations.SingleAsync(x => x.Id == created.Id)).UpdatedAt.UtcDateTime.Kind);
    }

    [Fact]
    public async Task Configuration_rejects_invalid_positions_and_delete_of_linked_macro()
    {
        await using var connection = await OpenConnectionAsync();
        await using var context = CreateContext(connection);
        await context.Database.MigrateAsync();
        var repository = new ConfigurationRepository(context);

        var invalid = new MacroPadConfiguration([new MacroPage([])]);
        await Assert.ThrowsAsync<DbUpdateException>(() => repository.CreateAsync(invalid, CancellationToken.None));

        var valid = await repository.CreateAsync(
            new MacroPadConfiguration([new MacroPage([new MacroButton([])])]), CancellationToken.None);
        var execution = new ExecutionRepository(context);
        await execution.InsertAcceptedAsync(new MacroPad.Application.Execution.ExecutionRecord(
            Guid.NewGuid(), Guid.NewGuid(), valid.Id, MacroPad.Application.Execution.ExecutionStatus.Accepted,
            DateTimeOffset.UtcNow, null, null, null, null), CancellationToken.None);

        Assert.False(await repository.DeleteAsync(valid.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Configuration_update_uses_if_match_and_execution_request_is_unique()
    {
        await using var connection = await OpenConnectionAsync();
        await using var context = CreateContext(connection);
        await context.Database.MigrateAsync();
        var configurations = new ConfigurationRepository(context);
        var created = await configurations.CreateAsync(
            new MacroPadConfiguration([new MacroPage([new MacroButton([])])]), CancellationToken.None);

        var stale = created with { Configuration = new MacroPadConfiguration([new MacroPage([new MacroButton([new MacroAction(MacroActionTypes.Text)])])]) };
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => configurations.UpdateAsync(stale, CancellationToken.None));

        var executions = new ExecutionRepository(context);
        var record = new MacroPad.Application.Execution.ExecutionRecord(
            Guid.NewGuid(), Guid.NewGuid(), created.Id, MacroPad.Application.Execution.ExecutionStatus.Accepted,
            DateTimeOffset.UtcNow, null, null, null, null);
        await executions.InsertAcceptedAsync(record, CancellationToken.None);
        await Assert.ThrowsAsync<DbUpdateException>(() => executions.InsertAcceptedAsync(record, CancellationToken.None));
    }

    [Fact]
    public async Task Development_seed_persists_only_hash_and_production_is_rejected()
    {
        await using var connection = await OpenConnectionAsync();
        await using var context = CreateContext(connection);
        await context.Database.MigrateAsync();
        var hasher = new TokenHasher();
        var seeder = new DevelopmentDeviceSeeder(hasher);

        var seeded = await seeder.SeedAsync(context, "Development", CancellationToken.None);

        Assert.NotNull(seeded);
        Assert.NotNull(seeded!.RawToken);
        var stored = await context.Devices.SingleAsync(x => x.Id == seeded.DeviceId);
        Assert.NotEqual(seeded.RawToken, stored.TokenHash);
        Assert.True(hasher.Verify(seeded.RawToken!, stored.TokenHash));
        await Assert.ThrowsAsync<InvalidOperationException>(() => seeder.SeedAsync(context, "Production", CancellationToken.None));
    }

    [Fact]
    public async Task Non_development_seed_never_returns_raw_token()
    {
        await using var connection = await OpenConnectionAsync();
        await using var context = CreateContext(connection);
        await context.Database.MigrateAsync();
        var seeded = await new DevelopmentDeviceSeeder(new TokenHasher()).SeedAsync(context, "Staging", CancellationToken.None);
        Assert.Null(seeded!.RawToken);
    }

    private static async Task<SqliteConnection> OpenConnectionAsync()
    {
        var connection = new SqliteConnection($"Data Source={Path.Combine(Path.GetTempPath(), $"macropad-{Guid.NewGuid():N}.db")}");
        await connection.OpenAsync();
        return connection;
    }

    private static MacroPadDbContext CreateContext(SqliteConnection connection)
    {
        var context = new MacroPadDbContext(new DbContextOptionsBuilder<MacroPadDbContext>().UseSqlite(connection).Options);
        context.ApplyOperationalPragmasAsync().GetAwaiter().GetResult();
        return context;
    }

    private static async Task<(long ForeignKeys, string JournalMode, long BusyTimeout)> ReadPragmasAsync(SqliteConnection connection)
    {
        async Task<string> ScalarAsync(string sql)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            return (await command.ExecuteScalarAsync())?.ToString() ?? string.Empty;
        }

        return (long.Parse(await ScalarAsync("PRAGMA foreign_keys;")), await ScalarAsync("PRAGMA journal_mode;"), long.Parse(await ScalarAsync("PRAGMA busy_timeout;")));
    }
}
