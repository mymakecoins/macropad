using Avalonia.Controls;
using Avalonia.Threading;
using MacroPadServer.Views;
using Microsoft.Extensions.Logging;

namespace MacroPadServer.Services;

/// <summary>
/// Serviço para gerenciar janelas da aplicação e comunicação entre Worker Service e UI
/// </summary>
public class WindowManagerService : IDisposable
{
    private readonly ILogger<WindowManagerService>? _logger;
    private readonly ConnectionManager _connectionManager;
    private readonly NetworkInfoService _networkInfoService;
    private readonly IQrCodeService _qrCodeService;
    
    private MainWindow? _mainWindow;
    private QRCodeWindow? _qrCodeWindow;
    private NetworkInfoWindow? _networkInfoWindow;
    private SettingsWindow? _settingsWindow;
    
    private bool _disposed = false;

    public WindowManagerService(
        ILogger<WindowManagerService>? logger,
        ConnectionManager connectionManager,
        NetworkInfoService networkInfoService,
        IQrCodeService qrCodeService)
    {
        _logger = logger;
        _connectionManager = connectionManager;
        _networkInfoService = networkInfoService;
        _qrCodeService = qrCodeService;
    }

    /// <summary>
    /// Abre ou mostra a janela principal
    /// </summary>
    public void ShowMainWindow()
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (_mainWindow == null)
            {
                _mainWindow = new MainWindow(_connectionManager, _networkInfoService, this);
                _mainWindow.Closed += (s, e) => _mainWindow = null;
            }
            
            _mainWindow.Show();
            _mainWindow.Activate();
            _logger?.LogInformation("Janela principal exibida");
        });
    }

    /// <summary>
    /// Fecha a janela principal
    /// </summary>
    public void CloseMainWindow()
    {
        Dispatcher.UIThread.Post(() =>
        {
            _mainWindow?.Close();
            _mainWindow = null;
        });
    }

    /// <summary>
    /// Abre ou mostra a janela de QR Code
    /// </summary>
    public void ShowQRCodeWindow()
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (_qrCodeWindow == null)
            {
                _qrCodeWindow = new QRCodeWindow(_qrCodeService, _networkInfoService, this);
                _qrCodeWindow.Closed += (s, e) => _qrCodeWindow = null;
            }
            
            _qrCodeWindow.Show();
            _qrCodeWindow.Activate();
            _logger?.LogInformation("Janela de QR Code exibida");
        });
    }

    /// <summary>
    /// Fecha a janela de QR Code
    /// </summary>
    public void CloseQRCodeWindow()
    {
        Dispatcher.UIThread.Post(() =>
        {
            _qrCodeWindow?.Close();
            _qrCodeWindow = null;
        });
    }

    /// <summary>
    /// Abre ou mostra a janela de informações de rede
    /// </summary>
    public void ShowNetworkInfoWindow()
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (_networkInfoWindow == null)
            {
                _networkInfoWindow = new NetworkInfoWindow(_connectionManager, _networkInfoService, this);
                _networkInfoWindow.Closed += (s, e) => _networkInfoWindow = null;
            }
            
            _networkInfoWindow.Show();
            _networkInfoWindow.Activate();
            _logger?.LogInformation("Janela de informações de rede exibida");
        });
    }

    /// <summary>
    /// Fecha a janela de informações de rede
    /// </summary>
    public void CloseNetworkInfoWindow()
    {
        Dispatcher.UIThread.Post(() =>
        {
            _networkInfoWindow?.Close();
            _networkInfoWindow = null;
        });
    }

    /// <summary>
    /// Abre ou mostra a janela de configurações
    /// </summary>
    public void ShowSettingsWindow()
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (_settingsWindow == null)
            {
                _settingsWindow = new SettingsWindow(this);
                _settingsWindow.Closed += (s, e) => _settingsWindow = null;
            }
            
            _settingsWindow.Show();
            _settingsWindow.Activate();
            _logger?.LogInformation("Janela de configurações exibida");
        });
    }

    /// <summary>
    /// Fecha a janela de configurações
    /// </summary>
    public void CloseSettingsWindow()
    {
        Dispatcher.UIThread.Post(() =>
        {
            _settingsWindow?.Close();
            _settingsWindow = null;
        });
    }

    /// <summary>
    /// Fecha todas as janelas
    /// </summary>
    public void CloseAllWindows()
    {
        CloseMainWindow();
        CloseQRCodeWindow();
        CloseNetworkInfoWindow();
        CloseSettingsWindow();
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            CloseAllWindows();
            _disposed = true;
        }
    }
}





