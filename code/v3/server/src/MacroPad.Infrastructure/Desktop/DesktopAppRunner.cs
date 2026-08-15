using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using Microsoft.Extensions.DependencyInjection;
using MacroPad.Infrastructure.Desktop.ViewModels;
using MacroPad.Infrastructure.Desktop.Views;

namespace MacroPad.Infrastructure.Desktop;

public sealed class App : Avalonia.Application
{
    public static IServiceProvider? ServiceProvider { get; set; }

    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && ServiceProvider is not null)
        {
            var statusVm = ServiceProvider.GetRequiredService<ServerStatusViewModel>();
            var pairingVm = ServiceProvider.GetRequiredService<PairingSessionViewModel>();
            var deviceVm = ServiceProvider.GetRequiredService<DeviceManagerViewModel>();
            var autostartVm = ServiceProvider.GetRequiredService<AutostartViewModel>();
            var backupVm = ServiceProvider.GetRequiredService<BackupViewModel>();
            var waylandVm = ServiceProvider.GetRequiredService<WaylandWarningViewModel>();

            desktop.MainWindow = new MainWindow(statusVm, pairingVm, deviceVm, autostartVm, backupVm, waylandVm);
        }

        base.OnFrameworkInitializationCompleted();
    }
}

public static class DesktopAppRunner
{
    public static void RunDesktopApp(IServiceProvider serviceProvider, string[] args)
    {
        App.ServiceProvider = serviceProvider;
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace()
            .StartWithClassicDesktopLifetime(args);
    }
}
