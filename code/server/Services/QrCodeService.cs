using System.Text;
using System.Text.Json;
using MacroPadServer.Models;
using MacroPadServer.Utils;
using Microsoft.Extensions.Logging;
using QRCoder;

namespace MacroPadServer.Services;

/// <summary>
/// Serviço para geração de QR Codes de pareamento
/// </summary>
public class QrCodeService : IQrCodeService, IDisposable
{
    private readonly ILogger<QrCodeService> _logger;
    private readonly DiscoveryService _discoveryService;
    private readonly NetworkInfoService _networkInfoService;
    private readonly Timer? _regenerationTimer;
    private byte[]? _cachedQrCode;
    private string? _cachedQrCodeData;
    private DateTime _qrCodeExpiration;
    private readonly object _lock = new();

    public event EventHandler<QrCodeUpdatedEventArgs>? QrCodeUpdated;

    public QrCodeService(
        ILogger<QrCodeService> logger,
        DiscoveryService discoveryService,
        NetworkInfoService networkInfoService)
    {
        _logger = logger;
        _discoveryService = discoveryService;
        _networkInfoService = networkInfoService;

        // Gerar QR Code inicial
        _ = Task.Run(async () => await RegenerateQrCodeAsync());

        // Configurar timer para regeneração automática antes da expiração
        _regenerationTimer = new Timer(
            async _ => await RegenerateQrCodeAsync(),
            null,
            TimeSpan.FromMinutes(4), // Regenerar 1 minuto antes da expiração (PIN expira em 5 min)
            TimeSpan.FromMinutes(4));
    }

    public async Task<byte[]> GeneratePairingQrCodeAsync(int size = 512)
    {
        lock (_lock)
        {
            // Se temos um QR Code em cache e ainda não expirou, retornar cache
            if (_cachedQrCode != null && DateTime.UtcNow < _qrCodeExpiration)
            {
                return _cachedQrCode;
            }
        }

        // Se expirou ou não existe, regenerar
        await RegenerateQrCodeAsync();

        lock (_lock)
        {
            return _cachedQrCode ?? Array.Empty<byte>();
        }
    }

    public async Task<string> GetPairingQrCodeDataAsync()
    {
        lock (_lock)
        {
            // Se temos dados em cache e ainda não expirou, retornar cache
            if (_cachedQrCodeData != null && DateTime.UtcNow < _qrCodeExpiration)
            {
                return _cachedQrCodeData;
            }
        }

        // Se expirou ou não existe, regenerar
        await RegenerateQrCodeAsync();

        lock (_lock)
        {
            return _cachedQrCodeData ?? string.Empty;
        }
    }

    public async Task RegenerateQrCodeAsync()
    {
        try
        {
            // Gerar novo PIN
            var pin = _discoveryService.GeneratePairingPin();
            var expirationTime = DateTime.UtcNow.AddMinutes(5); // PIN expira em 5 minutos

            // Obter informações do servidor
            var serverIp = _networkInfoService.GetLocalIpAddress();
            var serverId = _discoveryService.ServerId;
            var serverName = _discoveryService.ServerName;
            var serverPort = _discoveryService.ServerWebSocketPort;

            // Criar dados do QR Code
            var qrData = new QrCodePairingData
            {
                Type = "MACRO_PAD_PAIRING",
                Version = "1.0",
                Server = new ServerInfo
                {
                    Id = serverId,
                    Name = serverName,
                    Ip = serverIp,
                    Port = serverPort
                },
                Pairing = new PairingInfo
                {
                    Pin = pin,
                    ExpiresAt = expirationTime.ToString("O") // ISO 8601 format
                }
            };

            // Serializar para JSON
            var jsonData = JsonSerializer.Serialize(qrData, JsonOptions.Default);
            _logger.LogInformation("QR Code regenerado com PIN: {Pin}", pin);

            // Gerar QR Code
            using var qrGenerator = new QRCodeGenerator();
            var qrCodeData = qrGenerator.CreateQrCode(jsonData, QRCodeGenerator.ECCLevel.Q);
            
            using var qrCode = new PngByteQRCode(qrCodeData);
            // Calcular pixels por módulo baseado no tamanho desejado (padrão 512px)
            // Assumindo ~25 módulos para um QR Code médio, usar ~20 pixels por módulo
            var pixelsPerModule = 20;
            var qrCodeBytes = qrCode.GetGraphic(pixelsPerModule);

            // Atualizar cache
            lock (_lock)
            {
                _cachedQrCode = qrCodeBytes;
                _cachedQrCodeData = jsonData;
                _qrCodeExpiration = expirationTime;
            }

            // Disparar evento
            QrCodeUpdated?.Invoke(this, new QrCodeUpdatedEventArgs
            {
                UpdatedAt = DateTime.UtcNow,
                Pin = pin
            });

            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao gerar QR Code");
            throw;
        }
    }

    public void Dispose()
    {
        _regenerationTimer?.Dispose();
    }
}

