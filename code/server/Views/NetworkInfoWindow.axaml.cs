using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MacroPadServer.Services;

namespace MacroPadServer.Views;

public partial class NetworkInfoWindow : Window
{
    private readonly ConnectionManager _connectionManager;
    private readonly NetworkInfoService _networkInfoService;
    private readonly WindowManagerService _windowManager;
    private readonly System.Timers.Timer _updateTimer;

    public NetworkInfoWindow(ConnectionManager connectionManager, NetworkInfoService networkInfoService, WindowManagerService windowManager)
    {
        InitializeComponent();
        
        _connectionManager = connectionManager;
        _networkInfoService = networkInfoService;
        _windowManager = windowManager;

        CopyIpButton.Click += OnCopyIpButtonClick;

        // Atualizar informações periodicamente
        _updateTimer = new System.Timers.Timer(2000); // Atualizar a cada 2 segundos
        _updateTimer.Elapsed += (s, e) =>
        {
            try
            {
                UpdateInfo();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro no timer de atualização: {ex.Message}");
            }
        };
        _updateTimer.Start();

        UpdateInfo();
    }

    private void UpdateInfo()
    {
        try
        {
            var networkInfo = _networkInfoService.GetServerNetworkInfo();
            var connectedClients = _connectionManager.TotalConnectedClients;

            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                try
                {
                    ServerNameText.Text = Environment.MachineName;
                    PrimaryIpText.Text = networkInfo.PrimaryIp;
                    WebSocketPortText.Text = networkInfo.Port.ToString();
                    UdpPortText.Text = "8765"; // Porta UDP fixa
                    ClientsCountText.Text = connectedClients.ToString();
                    
                    WebSocketAddressText.Text = $"ws://{networkInfo.PrimaryIp}:{networkInfo.Port}";
                    WebSocketStatus.Status = connectedClients > 0 ? "connected" : "disconnected";

                    // Atualizar interfaces de rede
                    var interfaces = GetNetworkInterfaces();
                    NetworkInterfacesList.ItemsSource = interfaces;

                    // Verificar status USB (simplificado - sempre desconectado por enquanto)
                    UsbSerialStatus.Status = "disconnected";
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Erro ao atualizar informações na UI: {ex.Message}");
                }
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao atualizar informações: {ex.Message}");
        }
    }

    private List<NetworkInterfaceInfo> GetNetworkInterfaces()
    {
        var interfaces = new List<NetworkInterfaceInfo>();

        try
        {
            var networkInterfaces = NetworkInterface.GetAllNetworkInterfaces()
                .Where(ni => ni.OperationalStatus == OperationalStatus.Up
                          && ni.NetworkInterfaceType != NetworkInterfaceType.Loopback
                          && ni.NetworkInterfaceType != NetworkInterfaceType.Tunnel);

            foreach (var ni in networkInterfaces)
            {
                var ipProperties = ni.GetIPProperties();
                var ipAddresses = ipProperties.UnicastAddresses
                    .Where(addr => addr.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork
                                && !System.Net.IPAddress.IsLoopback(addr.Address))
                    .Select(addr => addr.Address.ToString())
                    .ToList();

                foreach (var ip in ipAddresses)
                {
                    interfaces.Add(new NetworkInterfaceInfo
                    {
                        Name = ni.Name,
                        IpAddress = ip
                    });
                }
            }
        }
        catch
        {
            // Ignorar erros
        }

        return interfaces;
    }

    private async void OnCopyIpButtonClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var address = _networkInfoService.GetFormattedServerAddress();
            await TopLevel.GetTopLevel(this)!.Clipboard!.SetTextAsync(address);
            
            CopyIpButton.Content = "IP Copiado!";
            await System.Threading.Tasks.Task.Delay(2000);
            CopyIpButton.Content = "Copiar Endereço IP";
        }
        catch
        {
            // Ignorar erros
        }
    }

    protected override void OnClosed(System.EventArgs e)
    {
        _updateTimer?.Stop();
        _updateTimer?.Dispose();
        base.OnClosed(e);
    }
}

public class NetworkInterfaceInfo
{
    public string Name { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
}

