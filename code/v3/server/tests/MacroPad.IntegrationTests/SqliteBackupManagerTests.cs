using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MacroPad.Infrastructure.Persistence;

namespace MacroPad.IntegrationTests;

public sealed class SqliteBackupManagerTests
{
    [Fact]
    public async Task CreateBackupAsync_creates_consistent_sqlite_backup_file()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"macropad-orig-{Guid.NewGuid():N}.db");
        var backupDir = Path.Combine(Path.GetTempPath(), $"macropad-backups-{Guid.NewGuid():N}");

        try
        {
            var options = new DbContextOptionsBuilder<MacroPadDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            await using (var db = new MacroPadDbContext(options))
            {
                await db.Database.MigrateAsync();
            }

            var backupManager = new SqliteBackupManager(options, backupDir);
            var backupFilePath = await backupManager.CreateBackupAsync(backupDir, CancellationToken.None);

            Assert.True(File.Exists(backupFilePath));
            Assert.True(new FileInfo(backupFilePath).Length > 0);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
            if (Directory.Exists(backupDir)) Directory.Delete(backupDir, true);
        }
    }
}
