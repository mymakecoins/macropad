namespace MacroPad.Infrastructure.Platform;

public sealed class LinuxAutostartService : IAutostartService
{
    private readonly string _autostartDir;
    private readonly string _executablePath;
    private const string DesktopFileName = "macropad.desktop";

    public LinuxAutostartService(string? customAutostartDir = null, string? customExecutablePath = null)
    {
        _autostartDir = customAutostartDir ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".config",
            "autostart");
        _executablePath = customExecutablePath ?? Environment.ProcessPath ?? "/usr/bin/macropad";
    }

    public bool IsAutostartEnabled()
    {
        var filePath = Path.Combine(_autostartDir, DesktopFileName);
        return File.Exists(filePath);
    }

    public async Task SetAutostartEnabledAsync(bool enabled)
    {
        var filePath = Path.Combine(_autostartDir, DesktopFileName);
        if (enabled)
        {
            if (!Directory.Exists(_autostartDir))
            {
                Directory.CreateDirectory(_autostartDir);
            }

            var desktopFileContent = $"""
                [Desktop Entry]
                Type=Application
                Name=MacroPad Server
                Comment=MacroPad Remote Server Daemon
                Exec={_executablePath}
                Icon=macropad
                Terminal=false
                Categories=Utility;
                X-GNOME-Autostart-enabled=true
                """;

            await File.WriteAllTextAsync(filePath, desktopFileContent);
        }
        else
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
    }
}
