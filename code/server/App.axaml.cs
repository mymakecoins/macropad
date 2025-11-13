using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using MacroPadServer.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Threading.Tasks;

namespace MacroPadServer;

public partial class App : Application
{
    private IHost? _host;
    private WindowManagerService? _windowManager;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Inicializar Worker Service em background
            _ = Task.Run(async () =>
            {
                try
                {
                    _host = Program.CreateHostBuilder(Array.Empty<string>()).Build();
                    _windowManager = _host.Services.GetRequiredService<WindowManagerService>();
                    
                    // Iniciar Worker Service
                    await _host.StartAsync();
                    
                    // Mostrar janela principal após inicialização
                    await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                    {
                        try
                        {
                            _windowManager?.ShowMainWindow();
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Erro ao mostrar janela principal: {ex.Message}");
                        }
                    });
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Erro ao inicializar Worker Service: {ex.Message}");
                    // Tentar mostrar mensagem de erro na UI
                    await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                    {
                        // Poderia mostrar um diálogo de erro aqui
                        System.Diagnostics.Debug.WriteLine("Falha ao inicializar serviços. Verifique os logs.");
                    });
                }
            });

            desktop.Exit += (s, e) =>
            {
                _host?.StopAsync().Wait();
                _host?.Dispose();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}

