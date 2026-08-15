using Microsoft.EntityFrameworkCore;

namespace MacroPad.Infrastructure.Persistence;

public sealed class SqliteBackupManager(
    DbContextOptions<MacroPadDbContext> options,
    string? defaultBackupDirectory = null)
{
    private readonly DbContextOptions<MacroPadDbContext> _options = options;
    private readonly string _defaultBackupDirectory = defaultBackupDirectory ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".local", "share", "macropad", "backups");

    public async Task<string> CreateBackupAsync(string? targetDirectory = null, CancellationToken ct = default)
    {
        var targetDir = targetDirectory ?? _defaultBackupDirectory;

        if (!Directory.Exists(targetDir))
        {
            Directory.CreateDirectory(targetDir);
        }

        var fileName = $"macropad-backup-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.db";
        var backupPath = Path.Combine(targetDir, fileName);

        await using var db = new MacroPadDbContext(_options);

        // Executar VACUUM INTO para criar cópia transacionalmente consistente sem corrupção
#pragma warning disable EF1002 // SQLite VACUUM INTO command requires string literal path
        await db.Database.ExecuteSqlRawAsync($"VACUUM INTO '{backupPath}'", ct);
#pragma warning restore EF1002

        return backupPath;
    }
}
