using MacroPadServer.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;

namespace MacroPadServer;

public class Program
{
    public static void Main(string[] args)
    {
        CreateHostBuilder(args).Build().Run();
    }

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

