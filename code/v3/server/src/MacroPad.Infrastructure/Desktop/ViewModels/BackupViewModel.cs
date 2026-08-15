using MacroPad.Infrastructure.Persistence;

namespace MacroPad.Infrastructure.Desktop.ViewModels;

public sealed class BackupViewModel
{
    private readonly SqliteBackupManager _backupManager;

    public BackupViewModel(SqliteBackupManager backupManager)
    {
        _backupManager = backupManager;
    }

    public bool HasBackupCreated => LastBackupPath is not null;
    public string? LastBackupPath { get; private set; }
    public DateTimeOffset? LastBackupTimeUtc { get; private set; }
    public bool IsBackingUp { get; private set; }
    public string? ErrorMessage { get; private set; }

    public async Task TriggerBackupAsync(string? targetDirectory = null, CancellationToken ct = default)
    {
        IsBackingUp = true;
        ErrorMessage = null;
        try
        {
            LastBackupPath = await _backupManager.CreateBackupAsync(targetDirectory, ct);
            LastBackupTimeUtc = DateTimeOffset.UtcNow;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            throw;
        }
        finally
        {
            IsBackingUp = false;
        }
    }
}
