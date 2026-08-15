using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MacroPad.Application.Access;
using MacroPad.Application.Execution;
using MacroPad.Infrastructure.Desktop.ViewModels;
using MacroPad.Infrastructure.Persistence;
using MacroPad.Infrastructure.Platform;
using MacroPad.Infrastructure.Security;

namespace MacroPad.IntegrationTests;

public sealed class DesktopViewModelsTests
{
    [Fact]
    public void ServerStatusViewModel_displays_server_and_session_details()
    {
        var sessionDetector = new LinuxSessionDetector(new Dictionary<string, string?> { ["XDG_SESSION_TYPE"] = "wayland" });
        var vm = new ServerStatusViewModel(sessionDetector, "http://127.0.0.1:5000");

        Assert.True(vm.IsRunning);
        Assert.Equal("http://127.0.0.1:5000", vm.ServerUrl);
        Assert.Equal(LinuxSessionType.Wayland, vm.SessionType);
    }

    [Fact]
    public async Task PairingSessionViewModel_starts_session_and_updates_pin_and_expiration()
    {
        await using var connection = await OpenConnectionAsync();
        await using var db = CreateContext(connection);
        await db.Database.MigrateAsync();

        var store = new PairingSessionStore(db);
        var clock = new SystemClock();
        var hasher = new TokenHasher();
        var handler = new CreatePairingSessionHandler(store, clock, hasher);

        var vm = new PairingSessionViewModel(handler);
        Assert.False(vm.HasActiveSession);

        await vm.StartSessionAsync("http://127.0.0.1:5000", CancellationToken.None);

        Assert.True(vm.HasActiveSession);
        Assert.NotEmpty(vm.Pin);
        Assert.Equal(6, vm.Pin.Length);
        Assert.True(vm.RemainingSeconds > 0 && vm.RemainingSeconds <= 120);
        Assert.NotNull(vm.QrCodeMatrix);
        Assert.Equal(25, vm.QrCodeMatrix.GetLength(0));
    }

    [Fact]
    public async Task DeviceManagerViewModel_loads_and_revokes_devices()
    {
        await using var connection = await OpenConnectionAsync();
        await using var db = CreateContext(connection);
        await db.Database.MigrateAsync();

        var repository = new DeviceRepository(db);
        var tokenHasher = new TokenHasher();
        var clock = new SystemClock();

        var listHandler = new ListDevicesHandler(repository);
        var revokeHandler = new RevokeDeviceHandler(repository, clock);

        var device = MacroPad.Domain.Access.AuthorizedDevice.Create(
            Guid.NewGuid(),
            "Pixel 8",
            Guid.NewGuid(),
            tokenHasher.Hash("test-raw-token"),
            DateTimeOffset.UtcNow);

        await repository.SaveDeviceAsync(device, CancellationToken.None);

        var vm = new DeviceManagerViewModel(listHandler, revokeHandler);
        await vm.LoadDevicesAsync(CancellationToken.None);

        Assert.Single(vm.Devices);
        Assert.Equal("Pixel 8", vm.Devices[0].Name);
        Assert.False(vm.Devices[0].IsRevoked);

        await vm.RevokeDeviceAsync(device.Id, CancellationToken.None);

        Assert.True(vm.Devices[0].IsRevoked);
    }

    private static async Task<SqliteConnection> OpenConnectionAsync()
    {
        var connection = new SqliteConnection($"Data Source={Path.Combine(Path.GetTempPath(), $"macropad-vmtest-{Guid.NewGuid():N}.db")}");
        await connection.OpenAsync();
        return connection;
    }

    private static MacroPadDbContext CreateContext(SqliteConnection connection)
    {
        var context = new MacroPadDbContext(new DbContextOptionsBuilder<MacroPadDbContext>().UseSqlite(connection).Options);
        context.ApplyOperationalPragmasAsync().GetAwaiter().GetResult();
        return context;
    }
}
