using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using MacroPadServer.Models;
using MacroPadServer.Utils;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MacroPadServer.Services;

public class DiscoveryService : BackgroundService
{
    private const int DiscoveryPort = 8765;
    private const int WebSocketPort = 8766;
    private const int PairingPinExpirationSeconds = 300;

    private readonly ILogger<DiscoveryService> _logger;
    private readonly string _serverId;
    private readonly string _serverName;
    private readonly ConcurrentDictionary<string, (string ClientId, DateTime ExpirationTime)> _pairingPins;
    private UdpClient? _udpClient;

    public DiscoveryService(ILogger<DiscoveryService> logger)
    {
        _logger = logger;
        _serverId = Guid.NewGuid().ToString();
        _serverName = $"Macro Pad Server ({Environment.MachineName})";
        _pairingPins = new ConcurrentDictionary<string, (string, DateTime)>();
    }

    public string ServerId => _serverId;
    public string ServerName => _serverName;
    public int ServerWebSocketPort => WebSocketPort;

    public string GeneratePairingPin()
    {
        var random = new Random();
        var pin = string.Join("", Enumerable.Range(0, 6).Select(_ => random.Next(0, 10).ToString()));
        var clientId = Guid.NewGuid().ToString();
        var expirationTime = DateTime.UtcNow.AddSeconds(PairingPinExpirationSeconds);

        _pairingPins.AddOrUpdate(pin, (clientId, expirationTime), (key, oldValue) => (clientId, expirationTime));

        // Limpar PINs expirados
        CleanExpiredPins();

        _logger.LogInformation("PIN de pareamento gerado: {Pin}", pin);
        return pin;
    }

    private void CleanExpiredPins()
    {
        var expiredKeys = _pairingPins
            .Where(kvp => kvp.Value.ExpirationTime < DateTime.UtcNow)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in expiredKeys)
        {
            _pairingPins.TryRemove(key, out _);
        }
    }

    /// <summary>
    /// Valida um PIN de pareamento
    /// </summary>
    /// <param name="pin">PIN a ser validado</param>
    /// <returns>True se o PIN é válido e não expirou, False caso contrário</returns>
    public bool ValidatePairingPin(string pin)
    {
        CleanExpiredPins();

        if (string.IsNullOrWhiteSpace(pin))
        {
            return false;
        }

        if (!_pairingPins.TryGetValue(pin, out var pinInfo))
        {
            _logger.LogDebug("PIN inválido: {Pin}", pin);
            return false;
        }

        if (pinInfo.ExpirationTime < DateTime.UtcNow)
        {
            _logger.LogDebug("PIN expirado: {Pin}", pin);
            _pairingPins.TryRemove(pin, out _);
            return false;
        }

        _logger.LogInformation("PIN validado com sucesso: {Pin}", pin);
        return true;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            _udpClient = new UdpClient(DiscoveryPort);
            _udpClient.EnableBroadcast = true;

            _logger.LogInformation("Serviço de descoberta UDP iniciado na porta {Port}", DiscoveryPort);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var result = await _udpClient.ReceiveAsync(stoppingToken);
                    var message = Encoding.UTF8.GetString(result.Buffer);

                    if (message == "MACRO_PAD_DISCOVERY")
                    {
                        await HandleDiscoveryRequest(result.RemoteEndPoint);
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro ao processar mensagem UDP");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao iniciar serviço de descoberta UDP");
        }
    }

    private async Task HandleDiscoveryRequest(IPEndPoint remoteEndPoint)
    {
        try
        {
            var localIp = GetLocalIpAddress();
            var response = new
            {
                type = "DISCOVERY_RESPONSE",
                server = new
                {
                    id = _serverId,
                    name = _serverName,
                    ip = localIp,
                    port = ServerWebSocketPort
                }
            };

            var json = JsonSerializer.Serialize(response, JsonOptions.Default);
            var bytes = Encoding.UTF8.GetBytes(json);

            if (_udpClient != null)
            {
                await _udpClient.SendAsync(bytes, bytes.Length, remoteEndPoint);
                _logger.LogDebug("Resposta de descoberta enviada para {EndPoint}", remoteEndPoint);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao enviar resposta de descoberta");
        }
    }

    private string GetLocalIpAddress()
    {
        try
        {
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.Connect("8.8.8.8", 80);
            var endPoint = socket.LocalEndPoint as IPEndPoint;
            return endPoint?.Address.ToString() ?? "127.0.0.1";
        }
        catch
        {
            return "127.0.0.1";
        }
    }

    public override void Dispose()
    {
        _udpClient?.Dispose();
        base.Dispose();
    }
}

