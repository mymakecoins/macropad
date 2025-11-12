using System.Collections.Concurrent;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using MacroPadServer.Models;
using MacroPadServer.Utils;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MacroPadServer.Services;

public class WebSocketService : BackgroundService
{
    private const int WebSocketPort = 8766;

    private readonly ILogger<WebSocketService> _logger;
    private readonly MacroEngine _macroEngine;
    private readonly ConcurrentDictionary<string, WebSocket> _clients;
    private HttpListener? _httpListener;

    public WebSocketService(ILogger<WebSocketService> logger, MacroEngine macroEngine)
    {
        _logger = logger;
        _macroEngine = macroEngine;
        _clients = new ConcurrentDictionary<string, WebSocket>();
    }

    public int ConnectedClientsCount => _clients.Count;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            _httpListener = new HttpListener();
            
            // Tentar escutar em todas as interfaces primeiro
            // Se falhar, tentar apenas em localhost
            try
            {
                _httpListener.Prefixes.Add($"http://+:{WebSocketPort}/");
                _httpListener.Start();
                _logger.LogInformation("Servidor WebSocket iniciado em http://0.0.0.0:{Port}", WebSocketPort);
            }
            catch (HttpListenerException)
            {
                // Se falhar, tentar apenas em localhost
                _httpListener.Prefixes.Clear();
                _httpListener.Prefixes.Add($"http://localhost:{WebSocketPort}/");
                _httpListener.Start();
                _logger.LogInformation("Servidor WebSocket iniciado em http://localhost:{Port} (modo limitado)", WebSocketPort);
                _logger.LogWarning("Servidor WebSocket está escutando apenas em localhost. Para escutar em todas as interfaces, execute com permissões de administrador ou configure permissões apropriadas.");
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var context = await _httpListener.GetContextAsync();
                    if (context.Request.IsWebSocketRequest)
                    {
                        _ = Task.Run(() => HandleWebSocketConnection(context, stoppingToken), stoppingToken);
                    }
                    else
                    {
                        context.Response.StatusCode = 400;
                        context.Response.Close();
                    }
                }
                catch (HttpListenerException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro ao aceitar conexão WebSocket");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao iniciar servidor WebSocket");
        }
    }

    private async Task HandleWebSocketConnection(HttpListenerContext context, CancellationToken stoppingToken)
    {
        WebSocket? webSocket = null;
        string? clientId = null;

        try
        {
            var webSocketContext = await context.AcceptWebSocketAsync(null);
            webSocket = webSocketContext.WebSocket;
            clientId = Guid.NewGuid().ToString();

            _clients.TryAdd(clientId, webSocket);
            _logger.LogInformation("Nova conexão WebSocket: {ClientId}", clientId);

            // Enviar mensagem de boas-vindas
            var welcomeMessage = new Message(MessageType.Status)
                .WithData("status", "connected");
            await SendMessage(webSocket, welcomeMessage, stoppingToken);

            // Processar mensagens
            await ProcessMessages(webSocket, clientId, stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar conexão WebSocket {ClientId}", clientId);
        }
        finally
        {
            if (clientId != null)
            {
                _clients.TryRemove(clientId, out _);
                _logger.LogInformation("Cliente desconectado: {ClientId}", clientId);
            }

            if (webSocket != null && webSocket.State == WebSocketState.Open)
            {
                try
                {
                    await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", stoppingToken);
                }
                catch { }
            }
        }
    }

    private async Task ProcessMessages(WebSocket webSocket, string clientId, CancellationToken stoppingToken)
    {
        var buffer = new byte[4096];

        while (webSocket.State == WebSocketState.Open && !stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), stoppingToken);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", stoppingToken);
                    break;
                }

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var messageText = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    var response = await HandleMessage(messageText, clientId);

                    if (response != null)
                    {
                        await SendMessage(webSocket, response, stoppingToken);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar mensagem WebSocket");
                break;
            }
        }
    }

    private async Task<Message?> HandleMessage(string messageText, string clientId)
    {
        try
        {
            var jsonDoc = JsonDocument.Parse(messageText);
            var root = jsonDoc.RootElement;

            if (!root.TryGetProperty("type", out var typeElement))
            {
                return null;
            }

            var messageType = typeElement.GetString();

            return messageType switch
            {
                "PAIR" => await HandlePairMessage(root),
                "EXECUTE" => await HandleExecuteMessage(root),
                _ => null
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar mensagem: {Message}", messageText);
            return new Message(MessageType.Error)
                .WithData("error", ex.Message);
        }
    }

    private Task<Message> HandlePairMessage(JsonElement root)
    {
        // TODO: Implementar verificação de PIN
        var response = new Message(MessageType.PairSuccess);
        return Task.FromResult(response);
    }

    private async Task<Message> HandleExecuteMessage(JsonElement root)
    {
        if (!root.TryGetProperty("buttonId", out var buttonIdElement))
        {
            return new Message(MessageType.Error)
                .WithData("error", "buttonId não fornecido");
        }

        var buttonId = buttonIdElement.GetString();
        if (string.IsNullOrEmpty(buttonId))
        {
            return new Message(MessageType.Error)
                .WithData("error", "buttonId inválido");
        }

        try
        {
            await _macroEngine.ExecuteMacroAsync(buttonId);
            return new Message(MessageType.Status)
                .WithData("status", "executed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao executar macro {ButtonId}", buttonId);
            return new Message(MessageType.Error)
                .WithData("error", ex.Message);
        }
    }

    private async Task SendMessage(WebSocket webSocket, Message message, CancellationToken cancellationToken)
    {
        try
        {
            var json = JsonSerializer.Serialize(message, JsonOptions.Default);
            var bytes = Encoding.UTF8.GetBytes(json);
            var buffer = new ArraySegment<byte>(bytes);

            await webSocket.SendAsync(buffer, WebSocketMessageType.Text, true, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao enviar mensagem WebSocket");
        }
    }

    public override void Dispose()
    {
        _httpListener?.Stop();
        _httpListener?.Close();
        base.Dispose();
    }
}

