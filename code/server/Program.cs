using MacroPadServer.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.ReactiveUI;

namespace MacroPadServer;

public class Program
{
    // Método de inicialização do Avalonia
    [STAThread]
    public static void Main(string[] args)
    {
        // Verificar se deve iniciar UI ou apenas Worker Service
        var runUI = !args.Contains("--no-ui", StringComparer.OrdinalIgnoreCase);

        if (runUI)
        {
            BuildAvaloniaApp()
                .StartWithClassicDesktopLifetime(args);
        }
        else
        {
            // Modo apenas Worker Service (sem UI)
            CreateHostBuilder(args).Build().Run();
        }
    }

    // Configuração do Avalonia
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace()
            .UseReactiveUI();

    public static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .UseWindowsService()
            .UseSystemd()
            .ConfigureServices((hostContext, services) =>
            {
                services.AddSingleton<MacroEngine>();
                services.AddSingleton<ConnectionManager>();
                
                // Serviço de informações de rede
                services.AddSingleton<NetworkInfoService>();
                
                // Serviço de descoberta (deve ser singleton para compartilhar PINs)
                services.AddSingleton<DiscoveryService>();
                
                // Serviço de QR Code (depende de DiscoveryService e NetworkInfoService)
                services.AddSingleton<IQrCodeService, QrCodeService>();
                
                // WindowManagerService (gerencia janelas da UI)
                services.AddSingleton<WindowManagerService>();
                
                // Serviços de transporte
                services.AddHostedService<WebSocketService>();
                services.AddHostedService<UsbSerialService>();
                
                // Serviço de inicialização que registra os transportes
                services.AddHostedService<TransportInitializerService>();
                
                // Serviço HTTP para servir QR Code
                services.AddHostedService<QrCodeHttpService>();
                
                // Outros serviços
                services.AddHostedService<SystemTrayService>();
            })
            .ConfigureLogging(logging =>
            {
                logging.AddConsole();
                logging.AddDebug();
                logging.SetMinimumLevel(LogLevel.Information);
            });
}

