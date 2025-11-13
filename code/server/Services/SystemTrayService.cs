using System.Runtime.InteropServices;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MacroPadServer.Services;

#if WINDOWS
using System.Windows.Forms;
#endif

public class SystemTrayService : IHostedService
{
    private readonly ILogger<SystemTrayService> _logger;
    private readonly IHostApplicationLifetime _applicationLifetime;
    private readonly NetworkInfoService _networkInfoService;
    private readonly WindowManagerService? _windowManager;
#if WINDOWS
    private NotifyIcon? _notifyIcon;
    private Thread? _uiThread;
#endif
    private bool _disposed = false;

    public SystemTrayService(
        ILogger<SystemTrayService> logger, 
        IHostApplicationLifetime applicationLifetime,
        NetworkInfoService networkInfoService,
        WindowManagerService? windowManager = null)
    {
        _logger = logger;
        _applicationLifetime = applicationLifetime;
        _networkInfoService = networkInfoService;
        _windowManager = windowManager;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
#if WINDOWS
        // System Tray requer uma thread STA no Windows
        _uiThread = new Thread(() =>
        {
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var serverAddress = _networkInfoService.GetFormattedServerAddress();
            var serverIp = _networkInfoService.GetLocalIpAddress();

            _notifyIcon = new NotifyIcon
            {
                Icon = System.Drawing.SystemIcons.Application,
                Text = $"Macro Pad Server - {serverAddress}",
                Visible = true
            };

            var contextMenu = new ContextMenuStrip();
            
            // Exibir informações do servidor
            var serverInfoItem = new ToolStripMenuItem($"IP do Servidor: {serverAddress}")
            {
                Enabled = false,
                Font = new System.Drawing.Font(SystemFonts.DefaultFont, System.Drawing.FontStyle.Bold)
            };
            contextMenu.Items.Add(serverInfoItem);

            // Item para copiar IP
            var copyIpItem = new ToolStripMenuItem("Copiar IP");
            copyIpItem.Click += (sender, e) =>
            {
                try
                {
                    Clipboard.SetText(serverAddress);
                    _logger.LogInformation("IP copiado para área de transferência: {Address}", serverAddress);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro ao copiar IP para área de transferência");
                }
            };
            contextMenu.Items.Add(copyIpItem);

            contextMenu.Items.Add(new ToolStripSeparator());

            var showItem = new ToolStripMenuItem("Mostrar");
            showItem.Click += (sender, e) =>
            {
                _logger.LogInformation("Mostrar janela");
                _windowManager?.ShowMainWindow();
            };
            contextMenu.Items.Add(showItem);

            // Adicionar itens de menu rápido
            var qrCodeItem = new ToolStripMenuItem("Exibir QR Code");
            qrCodeItem.Click += (sender, e) => _windowManager?.ShowQRCodeWindow();
            contextMenu.Items.Add(qrCodeItem);

            var networkInfoItem = new ToolStripMenuItem("Informações de Rede");
            networkInfoItem.Click += (sender, e) => _windowManager?.ShowNetworkInfoWindow();
            contextMenu.Items.Add(networkInfoItem);

            var settingsItem = new ToolStripMenuItem("Configurações");
            settingsItem.Click += (sender, e) => _windowManager?.ShowSettingsWindow();
            contextMenu.Items.Add(settingsItem);

            contextMenu.Items.Add(new ToolStripSeparator());

            var quitItem = new ToolStripMenuItem("Sair");
            quitItem.Click += (sender, e) =>
            {
                _logger.LogInformation("Encerrando aplicação");
                _applicationLifetime.StopApplication();
            };
            contextMenu.Items.Add(quitItem);

            _notifyIcon.ContextMenuStrip = contextMenu;
            _notifyIcon.DoubleClick += (sender, e) =>
            {
                _logger.LogInformation("Duplo clique no ícone");
                _windowManager?.ShowMainWindow();
            };

            _logger.LogInformation("System Tray iniciado");

            Application.Run();
        })
        {
            IsBackground = false,
            Name = "SystemTrayUI"
        };

        _uiThread.SetApartmentState(ApartmentState.STA);
        _uiThread.Start();
#else
        _logger.LogWarning("System Tray não suportado nesta plataforma. Aplicação rodará em background.");
#endif

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
#if WINDOWS
        if (_notifyIcon != null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }

        Application.Exit();
#endif
        return Task.CompletedTask;
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
#if WINDOWS
                _notifyIcon?.Dispose();
#endif
            }
            _disposed = true;
        }
    }
}

