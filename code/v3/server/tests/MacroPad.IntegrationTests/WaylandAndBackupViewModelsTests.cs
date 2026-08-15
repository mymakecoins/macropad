using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MacroPad.Infrastructure.Desktop.ViewModels;
using MacroPad.Infrastructure.Persistence;
using MacroPad.Infrastructure.Platform;

namespace MacroPad.IntegrationTests;

public sealed class WaylandAndBackupViewModelsTests
{
    [Theory]
    [InlineData("wayland", true, "Sessão Wayland Detectada", "Aviso Wayland")]
    [InlineData("x11", false, "Sessão X11 Detectada", "Sessão X11")]
    public void WaylandWarningViewModel_reflects_session_type(
        string sessionEnv, bool isWayland, string expectedTitlePart, string expectedBadgeText)
    {
        var detector = new LinuxSessionDetector(new Dictionary<string, string?> { ["XDG_SESSION_TYPE"] = sessionEnv });
        var vm = new WaylandWarningViewModel(detector);

        Assert.Equal(isWayland, vm.IsWayland);
        Assert.Contains(expectedTitlePart, vm.Title);
        Assert.Equal(expectedBadgeText, vm.BadgeText);
        Assert.NotEmpty(vm.RecommendationText);
    }

    [Fact]
    public async Task BackupViewModel_creates_backup_and_updates_status()
    {
        var tempDbPath = Path.Combine(Path.GetTempPath(), $"macropad-backup-source-{Guid.NewGuid():N}.db");
        var backupDir = Path.Combine(Path.GetTempPath(), $"macropad-backup-dest-{Guid.NewGuid():N}");
        Directory.CreateDirectory(backupDir);

        await using (var conn = new SqliteConnection($"Data Source={tempDbPath}"))
        {
            await conn.OpenAsync();
            var options = new DbContextOptionsBuilder<MacroPadDbContext>().UseSqlite(conn).Options;
            await using var db = new MacroPadDbContext(options);
            await db.Database.MigrateAsync();
        }

        try
        {
            var options = new DbContextOptionsBuilder<MacroPadDbContext>().UseSqlite($"Data Source={tempDbPath}").Options;
            var backupManager = new SqliteBackupManager(options, backupDir);
            var vm = new BackupViewModel(backupManager);

            Assert.False(vm.HasBackupCreated);
            Assert.Null(vm.LastBackupPath);

            await vm.TriggerBackupAsync(backupDir, CancellationToken.None);

            Assert.True(vm.HasBackupCreated);
            Assert.NotNull(vm.LastBackupPath);
            Assert.True(File.Exists(vm.LastBackupPath));
            Assert.NotNull(vm.LastBackupTimeUtc);
        }
        finally
        {
            if (File.Exists(tempDbPath)) File.Delete(tempDbPath);
            if (Directory.Exists(backupDir)) Directory.Delete(backupDir, true);
        }
    }
}
