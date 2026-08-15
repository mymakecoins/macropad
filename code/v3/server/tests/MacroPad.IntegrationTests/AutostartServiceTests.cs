using MacroPad.Infrastructure.Desktop.ViewModels;
using MacroPad.Infrastructure.Platform;

namespace MacroPad.IntegrationTests;

public sealed class AutostartServiceTests
{
    [Fact]
    public async Task LinuxAutostartService_enables_and_disables_autostart_desktop_file()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"macropad-autostart-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var service = new LinuxAutostartService(tempDir, "/usr/bin/macropad");

            Assert.False(service.IsAutostartEnabled());

            await service.SetAutostartEnabledAsync(true);
            Assert.True(service.IsAutostartEnabled());
            var desktopFilePath = Path.Combine(tempDir, "macropad.desktop");
            Assert.True(File.Exists(desktopFilePath));
            var content = await File.ReadAllTextAsync(desktopFilePath);
            Assert.Contains("Exec=/usr/bin/macropad", content);
            Assert.Contains("Name=MacroPad Server", content);

            await service.SetAutostartEnabledAsync(false);
            Assert.False(service.IsAutostartEnabled());
            Assert.False(File.Exists(desktopFilePath));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    [Fact]
    public async Task AutostartViewModel_toggles_autostart_state()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"macropad-autostart-vmtest-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var service = new LinuxAutostartService(tempDir, "/usr/bin/macropad");
            var vm = new AutostartViewModel(service);

            Assert.False(vm.IsEnabled);

            await vm.ToggleAutostartAsync();
            Assert.True(vm.IsEnabled);

            await vm.ToggleAutostartAsync();
            Assert.False(vm.IsEnabled);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }
}
