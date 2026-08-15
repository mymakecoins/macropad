using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;

namespace MacroPadServer.Services;

public class NetworkInfoService
{
    private const int WebSocketPort = 8766;
    private readonly ILogger<NetworkInfoService>? _logger;

    public NetworkInfoService(ILogger<NetworkInfoService>? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// Obtém o endereço IP principal da máquina (não localhost)
    /// </summary>
    public string GetLocalIpAddress()
    {
        try
        {
            // Método 1: Tentar conectar a um endereço externo para descobrir a interface ativa
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.Connect("8.8.8.8", 80);
            var endPoint = socket.LocalEndPoint as IPEndPoint;
            if (endPoint != null && !IPAddress.IsLoopback(endPoint.Address))
            {
                _logger?.LogDebug("IP obtido via socket: {IP}", endPoint.Address);
                return endPoint.Address.ToString();
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Erro ao obter IP via socket, tentando método alternativo");
        }

        // Método 2: Buscar em todas as interfaces de rede
        try
        {
            var networkInterfaces = NetworkInterface.GetAllNetworkInterfaces()
                .Where(ni => ni.OperationalStatus == OperationalStatus.Up
                          && ni.NetworkInterfaceType != NetworkInterfaceType.Loopback
                          && ni.NetworkInterfaceType != NetworkInterfaceType.Tunnel);

            foreach (var networkInterface in networkInterfaces)
            {
                var ipProperties = networkInterface.GetIPProperties();
                var ipAddresses = ipProperties.UnicastAddresses
                    .Where(addr => addr.Address.AddressFamily == AddressFamily.InterNetwork
                                && !IPAddress.IsLoopback(addr.Address))
                    .Select(addr => addr.Address)
                    .ToList();

                if (ipAddresses.Any())
                {
                    // Priorizar interfaces com gateway (conectadas à internet)
                    var hasGateway = ipProperties.GatewayAddresses.Any();
                    var ip = hasGateway 
                        ? ipAddresses.First().ToString()
                        : ipAddresses.First().ToString();
                    
                    _logger?.LogDebug("IP obtido via interface {Interface}: {IP}", networkInterface.Name, ip);
                    return ip;
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Erro ao obter IP via interfaces de rede");
        }

        // Fallback: retornar localhost
        _logger?.LogWarning("Não foi possível obter IP não-localhost, retornando 127.0.0.1");
        return "127.0.0.1";
    }

    /// <summary>
    /// Obtém todos os endereços IP disponíveis (exceto localhost)
    /// </summary>
    public List<string> GetAllLocalIpAddresses()
    {
        var ipAddresses = new List<string>();

        try
        {
            var networkInterfaces = NetworkInterface.GetAllNetworkInterfaces()
                .Where(ni => ni.OperationalStatus == OperationalStatus.Up
                          && ni.NetworkInterfaceType != NetworkInterfaceType.Loopback
                          && ni.NetworkInterfaceType != NetworkInterfaceType.Tunnel);

            foreach (var networkInterface in networkInterfaces)
            {
                var ipProperties = networkInterface.GetIPProperties();
                var ips = ipProperties.UnicastAddresses
                    .Where(addr => addr.Address.AddressFamily == AddressFamily.InterNetwork
                                && !IPAddress.IsLoopback(addr.Address))
                    .Select(addr => addr.Address.ToString())
                    .ToList();

                ipAddresses.AddRange(ips);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Erro ao obter todos os IPs");
        }

        // Remover duplicatas e ordenar
        return ipAddresses.Distinct().ToList();
    }

    /// <summary>
    /// Obtém o endereço IP formatado com a porta do WebSocket
    /// </summary>
    public string GetFormattedServerAddress()
    {
        var ip = GetLocalIpAddress();
        return $"{ip}:{WebSocketPort}";
    }

    /// <summary>
    /// Obtém informações completas do servidor para exibição
    /// </summary>
    public ServerNetworkInfo GetServerNetworkInfo()
    {
        return new ServerNetworkInfo
        {
            PrimaryIp = GetLocalIpAddress(),
            AllIps = GetAllLocalIpAddresses(),
            Port = WebSocketPort,
            FormattedAddress = GetFormattedServerAddress()
        };
    }
}

public class ServerNetworkInfo
{
    public string PrimaryIp { get; set; } = string.Empty;
    public List<string> AllIps { get; set; } = new();
    public int Port { get; set; }
    public string FormattedAddress { get; set; } = string.Empty;
}






