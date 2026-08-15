using System.Net;
using System.Text;
using MacroPadServer.Utils;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MacroPadServer.Services;

/// <summary>
/// Serviço HTTP simples para servir o QR Code e dados de pareamento
/// </summary>
public class QrCodeHttpService : BackgroundService
{
    private const int HttpPort = 8767;
    private readonly ILogger<QrCodeHttpService> _logger;
    private readonly IQrCodeService _qrCodeService;
    private HttpListener? _httpListener;

    public QrCodeHttpService(
        ILogger<QrCodeHttpService> logger,
        IQrCodeService qrCodeService)
    {
        _logger = logger;
        _qrCodeService = qrCodeService;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            _httpListener = new HttpListener();
            
            // Tentar escutar em todas as interfaces primeiro
            try
            {
                _httpListener.Prefixes.Add($"http://+:{HttpPort}/");
                _httpListener.Start();
                _logger.LogInformation("Servidor HTTP de QR Code iniciado em http://0.0.0.0:{Port}", HttpPort);
            }
            catch (HttpListenerException)
            {
                // Se falhar, tentar apenas em localhost
                _httpListener.Prefixes.Clear();
                _httpListener.Prefixes.Add($"http://localhost:{HttpPort}/");
                _httpListener.Start();
                _logger.LogInformation("Servidor HTTP de QR Code iniciado em http://localhost:{Port} (modo limitado)", HttpPort);
                _logger.LogWarning("Servidor HTTP está escutando apenas em localhost. Para escutar em todas as interfaces, execute com permissões de administrador.");
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var context = await _httpListener.GetContextAsync();
                    _ = Task.Run(() => HandleRequest(context, stoppingToken), stoppingToken);
                }
                catch (HttpListenerException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro ao processar requisição HTTP");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao iniciar servidor HTTP de QR Code");
        }
    }

    private async Task HandleRequest(HttpListenerContext context, CancellationToken cancellationToken)
    {
        var request = context.Request;
        var response = context.Response;

        try
        {
            var path = request.Url?.AbsolutePath ?? "/";

            switch (path)
            {
                case "/api/qrcode":
                case "/api/qrcode.png":
                    await HandleQrCodeImageRequest(response, cancellationToken);
                    break;

                case "/api/qrcode/data":
                    await HandleQrCodeDataRequest(response, cancellationToken);
                    break;

                default:
                    response.StatusCode = 404;
                    var notFoundBytes = Encoding.UTF8.GetBytes("Not Found");
                    response.ContentLength64 = notFoundBytes.Length;
                    await response.OutputStream.WriteAsync(notFoundBytes, cancellationToken);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar requisição {Path}", request.Url?.AbsolutePath);
            response.StatusCode = 500;
            var errorBytes = Encoding.UTF8.GetBytes("Internal Server Error");
            response.ContentLength64 = errorBytes.Length;
            await response.OutputStream.WriteAsync(errorBytes, cancellationToken);
        }
        finally
        {
            response.Close();
        }
    }

    private async Task HandleQrCodeImageRequest(HttpListenerResponse response, CancellationToken cancellationToken)
    {
        try
        {
            var qrCodeBytes = await _qrCodeService.GeneratePairingQrCodeAsync(512);

            response.ContentType = "image/png";
            response.ContentLength64 = qrCodeBytes.Length;
            response.Headers.Add("Cache-Control", "no-cache, no-store, must-revalidate");
            response.Headers.Add("Pragma", "no-cache");
            response.Headers.Add("Expires", "0");

            await response.OutputStream.WriteAsync(qrCodeBytes, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao gerar QR Code para resposta HTTP");
            response.StatusCode = 500;
            var errorBytes = Encoding.UTF8.GetBytes("Error generating QR Code");
            response.ContentLength64 = errorBytes.Length;
            await response.OutputStream.WriteAsync(errorBytes, cancellationToken);
        }
    }

    private async Task HandleQrCodeDataRequest(HttpListenerResponse response, CancellationToken cancellationToken)
    {
        try
        {
            var qrCodeData = await _qrCodeService.GetPairingQrCodeDataAsync();
            var jsonBytes = Encoding.UTF8.GetBytes(qrCodeData);

            response.ContentType = "application/json";
            response.ContentLength64 = jsonBytes.Length;
            response.Headers.Add("Cache-Control", "no-cache, no-store, must-revalidate");
            response.Headers.Add("Pragma", "no-cache");
            response.Headers.Add("Expires", "0");

            await response.OutputStream.WriteAsync(jsonBytes, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao obter dados do QR Code para resposta HTTP");
            response.StatusCode = 500;
            var errorBytes = Encoding.UTF8.GetBytes("Error getting QR Code data");
            response.ContentLength64 = errorBytes.Length;
            await response.OutputStream.WriteAsync(errorBytes, cancellationToken);
        }
    }

    public override void Dispose()
    {
        _httpListener?.Stop();
        _httpListener?.Close();
        base.Dispose();
    }
}






