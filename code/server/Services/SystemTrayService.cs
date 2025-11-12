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
#if WINDOWS
    private NotifyIcon? _notifyIcon;
    private Thread? _uiThread;
#endif
    private bool _disposed = false;

    public SystemTrayService(ILogger<SystemTrayService> logger, IHostApplicationLifetime applicationLifetime)
    {
        _logger = logger;
        _applicationLifetime = applicationLifetime;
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

            _notifyIcon = new NotifyIcon
            {
                Icon = System.Drawing.SystemIcons.Application,
                Text = "Macro Pad Server",
                Visible = true
            };

            var contextMenu = new ContextMenuStrip();
            
            var showItem = new ToolStripMenuItem("Mostrar");
            showItem.Click += (sender, e) =>
            {
                _logger.LogInformation("Mostrar janela");
            };
            contextMenu.Items.Add(showItem);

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

