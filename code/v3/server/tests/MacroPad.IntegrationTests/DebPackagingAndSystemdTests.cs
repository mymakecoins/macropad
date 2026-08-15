namespace MacroPad.IntegrationTests;

public sealed class DebPackagingAndSystemdTests
{
    [Fact]
    public async Task SystemdServiceFile_contains_required_hardening_directives()
    {
        var rootDir = GetProjectRootDir();
        var serviceFilePath = Path.Combine(rootDir, "build", "macropad.service");

        Assert.True(File.Exists(serviceFilePath), $"Systemd service file should exist at {serviceFilePath}");

        var content = await File.ReadAllTextAsync(serviceFilePath);

        Assert.Contains("ExecStart=/usr/bin/macropad --no-gui", content);
        Assert.Contains("NoNewPrivileges=true", content);
        Assert.Contains("ProtectSystem=full", content);
        Assert.Contains("ProtectHome=read-only", content);
        Assert.Contains("ReadWritePaths=%h/.local/share/macropad", content);
        Assert.Contains("WantedBy=default.target", content);
    }

    [Fact]
    public async Task BuildScript_exists_and_configures_debian_control_without_xdotool()
    {
        var rootDir = GetProjectRootDir();
        var scriptPath = Path.Combine(rootDir, "build", "build-v3-deb.sh");

        Assert.True(File.Exists(scriptPath), $"Build script should exist at {scriptPath}");

        var content = await File.ReadAllTextAsync(scriptPath);

        Assert.Contains("Package: macropad-v3-server", content);
        Assert.Contains("Architecture: $ARCH", content);
        Assert.Contains("dpkg-deb --build", content);
        Assert.DoesNotContain("xdotool", content);
    }

    private static string GetProjectRootDir()
    {
        var dir = Directory.GetCurrentDirectory();
        while (dir is not null && !File.Exists(Path.Combine(dir, "run.sh")) && !Directory.Exists(Path.Combine(dir, "build")))
        {
            var parent = Directory.GetParent(dir);
            if (parent is null) break;
            dir = parent.FullName;
        }
        return dir ?? Directory.GetCurrentDirectory();
    }
}
