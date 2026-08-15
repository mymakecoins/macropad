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

public class WebSocketService : BackgroundService, ITransportService
{
    private const int WebSocketPort = 8766;

    private readonly ILogger<WebSocketService> _logger;
    private readonly MacroEngine _macroEngine;
    private readonly DiscoveryService _discoveryService;
    private readonly ConcurrentDictionary<string, WebSocket> _clients;
    private HttpListener? _httpListener;
    private bool _isActive;

    public WebSocketService(
        ILogger<WebSocketService> logger, 
        MacroEngine macroEngine,
        DiscoveryService discoveryService)
    {
        _logger = logger;
        _macroEngine = macroEngine;
        _discoveryService = discoveryService;
        _clients = new ConcurrentDictionary<string, WebSocket>();
        _isActive = false;
    }

    public string TransportName => "WebSocket";
    public bool IsActive => _isActive;
    public int ConnectedClientsCount => _clients.Count;

    public event EventHandler<TransportMessageEventArgs>? MessageReceived;
    public event EventHandler<TransportClientEventArgs>? ClientConnected;
    public event EventHandler<TransportClientEventArgs>? ClientDisconnected;

    public new Task StartAsync(CancellationToken cancellationToken)
    {
        _ = ExecuteAsync(cancellationToken);
        return Task.CompletedTask;
    }

    public new Task StopAsync(CancellationToken cancellationToken)
    {
        _isActive = false;
        _httpListener?.Stop();
        _httpListener?.Close();
        return Task.CompletedTask;
    }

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
                _isActive = true;
                _logger.LogInformation("Servidor WebSocket iniciado em http://0.0.0.0:{Port}", WebSocketPort);
            }
            catch (HttpListenerException)
            {
                // Se falhar, tentar apenas em localhost
                _httpListener.Prefixes.Clear();
                _httpListener.Prefixes.Add($"http://localhost:{WebSocketPort}/");
                _httpListener.Start();
                _isActive = true;
                _logger.LogInformation("Servidor WebSocket iniciado em http://localhost:{Port} (modo limitado)", WebSocketPort);
                _logger.LogWarning("Servidor WebSocket está escutando apenas em localhost. Para escutar em todas as interfaces, execute com permissões de administrador ou configure permissões apropriadas.");
            }

            while (!stoppingToken.IsCancellationRequested && _isActive)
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

            // Disparar evento de cliente conectado
            ClientConnected?.Invoke(this, new TransportClientEventArgs(clientId, TransportName));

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
                
                // Disparar evento de cliente desconectado
                ClientDisconnected?.Invoke(this, new TransportClientEventArgs(clientId, TransportName));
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
                    var message = ParseMessage(messageText);

                    if (message != null)
                    {
                        // Disparar evento de mensagem recebida (ConnectionManager processará)
                        MessageReceived?.Invoke(this, new TransportMessageEventArgs(clientId, message, TransportName));

                        // Manter compatibilidade: processar mensagem localmente também
                        // Isso será removido quando ConnectionManager estiver totalmente integrado
                        var response = await HandleMessage(messageText, clientId);
                        if (response != null)
                        {
                            await SendMessage(webSocket, response, stoppingToken);
                        }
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

    private Message? ParseMessage(string messageText)
    {
        try
        {
            // Tentar deserializar diretamente usando JsonSerializer
            var message = JsonSerializer.Deserialize<Message>(messageText, JsonOptions.Default);
            
            if (message == null)
            {
                return null;
            }

            // Se a mensagem não tem dados, tentar extrair propriedades extras do JSON
            var jsonDoc = JsonDocument.Parse(messageText);
            var root = jsonDoc.RootElement;

            // Copiar propriedades específicas (buttonId, pin, etc.) que não estão em "data"
            foreach (var prop in root.EnumerateObject())
            {
                if (prop.Name != "type" && prop.Name != "data")
                {
                    if (!message.Data.ContainsKey(prop.Name))
                    {
                        message.Data[prop.Name] = JsonSerializer.Deserialize<object>(prop.Value.GetRawText()) ?? string.Empty;
                    }
                }
            }

            return message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao fazer parse da mensagem: {Message}", messageText);
            return null;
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
        if (!root.TryGetProperty("pin", out var pinElement))
        {
            _logger.LogWarning("Mensagem de pareamento recebida sem PIN");
            return Task.FromResult(new Message(MessageType.PairFailed)
                .WithData("error", "PIN não fornecido"));
        }

        var pin = pinElement.GetString();
        if (string.IsNullOrWhiteSpace(pin))
        {
            _logger.LogWarning("Mensagem de pareamento recebida com PIN vazio");
            return Task.FromResult(new Message(MessageType.PairFailed)
                .WithData("error", "PIN inválido"));
        }

        // Validar PIN usando DiscoveryService
        if (_discoveryService.ValidatePairingPin(pin))
        {
            _logger.LogInformation("Pareamento bem-sucedido com PIN: {Pin}", pin);
            return Task.FromResult(new Message(MessageType.PairSuccess)
                .WithData("message", "Pareamento realizado com sucesso"));
        }
        else
        {
            _logger.LogWarning("Tentativa de pareamento com PIN inválido ou expirado: {Pin}", pin);
            return Task.FromResult(new Message(MessageType.PairFailed)
                .WithData("error", "PIN inválido ou expirado"));
        }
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

    public async Task<bool> SendMessageAsync(string clientId, Message message, CancellationToken cancellationToken)
    {
        if (!_clients.TryGetValue(clientId, out var webSocket))
        {
            return false;
        }

        if (webSocket.State != WebSocketState.Open)
        {
            return false;
        }

        try
        {
            await SendMessage(webSocket, message, cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao enviar mensagem para cliente {ClientId}", clientId);
            return false;
        }
    }

    public async Task BroadcastMessageAsync(Message message, CancellationToken cancellationToken)
    {
        var tasks = _clients
            .Where(kvp => kvp.Value.State == WebSocketState.Open)
            .Select(kvp => SendMessageAsync(kvp.Key, message, cancellationToken));

        await Task.WhenAll(tasks);
    }

    public override void Dispose()
    {
        _isActive = false;
        _httpListener?.Stop();
        _httpListener?.Close();
        base.Dispose();
    }
}

