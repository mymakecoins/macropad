using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;

namespace MacroPadServer.Services;

/// <summary>
/// Serviço de inicialização que registra os transportes no ConnectionManager
/// </summary>
public class TransportInitializerService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<TransportInitializerService> _logger;
    private WebSocketService? _webSocketService;
    private UsbSerialService? _usbSerialService;

    public TransportInitializerService(
        IServiceProvider serviceProvider,
        ILogger<TransportInitializerService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Registrando serviços de transporte...");
        
        // Obter instâncias dos serviços através do service provider
        // Usar um pequeno delay para garantir que os serviços foram criados
        _ = Task.Run(async () =>
        {
            await Task.Delay(1000, cancellationToken); // Aguardar serviços iniciarem
            
            try
            {
                var connectionManager = _serviceProvider.GetRequiredService<ConnectionManager>();
                
                // Obter serviços através do host
                var hostedServices = _serviceProvider.GetServices<IHostedService>();
                
                foreach (var service in hostedServices)
                {
                    if (service is WebSocketService ws)
                    {
                        _webSocketService = ws;
                        connectionManager.RegisterTransport(ws);
                        _logger.LogInformation("WebSocketService registrado no ConnectionManager");
                    }
                    else if (service is UsbSerialService usb)
                    {
                        _usbSerialService = usb;
                        connectionManager.RegisterTransport(usb);
                        _logger.LogInformation("UsbSerialService registrado no ConnectionManager");
                    }
                }
                
                _logger.LogInformation("Serviços de transporte registrados");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao registrar serviços de transporte");
            }
        }, cancellationToken);
        
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            var connectionManager = _serviceProvider.GetRequiredService<ConnectionManager>();
            
            if (_webSocketService != null)
            {
                connectionManager.UnregisterTransport(_webSocketService);
            }
            
            if (_usbSerialService != null)
            {
                connectionManager.UnregisterTransport(_usbSerialService);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao remover serviços de transporte");
        }
        
        return Task.CompletedTask;
    }
}

