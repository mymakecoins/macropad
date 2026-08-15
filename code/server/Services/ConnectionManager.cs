using MacroPadServer.Models;
using Microsoft.Extensions.Logging;

namespace MacroPadServer.Services;

/// <summary>
/// Gerenciador centralizado de conexões que roteia mensagens de múltiplos transportes
/// </summary>
public class ConnectionManager
{
    private readonly ILogger<ConnectionManager> _logger;
    private readonly MacroEngine _macroEngine;
    private readonly List<ITransportService> _transportServices;

    public ConnectionManager(ILogger<ConnectionManager> logger, MacroEngine macroEngine)
    {
        _logger = logger;
        _macroEngine = macroEngine;
        _transportServices = new List<ITransportService>();
    }

    /// <summary>
    /// Registra um serviço de transporte
    /// </summary>
    public void RegisterTransport(ITransportService transportService)
    {
        if (_transportServices.Contains(transportService))
        {
            _logger.LogWarning("Transporte {TransportName} já está registrado", transportService.TransportName);
            return;
        }

        _transportServices.Add(transportService);

        // Registrar handlers de eventos
        transportService.MessageReceived += OnMessageReceived;
        transportService.ClientConnected += OnClientConnected;
        transportService.ClientDisconnected += OnClientDisconnected;

        _logger.LogInformation("Transporte {TransportName} registrado", transportService.TransportName);
    }

    /// <summary>
    /// Remove um serviço de transporte
    /// </summary>
    public void UnregisterTransport(ITransportService transportService)
    {
        if (!_transportServices.Remove(transportService))
        {
            return;
        }

        // Remover handlers de eventos
        transportService.MessageReceived -= OnMessageReceived;
        transportService.ClientConnected -= OnClientConnected;
        transportService.ClientDisconnected -= OnClientDisconnected;

        _logger.LogInformation("Transporte {TransportName} removido", transportService.TransportName);
    }

    /// <summary>
    /// Obtém todos os transportes registrados
    /// </summary>
    public IEnumerable<ITransportService> GetTransports()
    {
        return _transportServices.AsReadOnly();
    }

    /// <summary>
    /// Obtém o número total de clientes conectados em todos os transportes
    /// </summary>
    public int TotalConnectedClients => _transportServices.Sum(t => t.ConnectedClientsCount);

    private void OnMessageReceived(object? sender, TransportMessageEventArgs e)
    {
        _logger.LogDebug("Mensagem recebida via {Transport} de {ClientId}: {Type}",
            e.TransportName, e.ClientId, e.Message.MessageType);

        // Processar mensagem baseado no tipo
        _ = Task.Run(async () =>
        {
            try
            {
                var response = await ProcessMessage(e.Message, e.ClientId, e.TransportName);
                if (response != null && sender is ITransportService transport)
                {
                    await transport.SendMessageAsync(e.ClientId, response, CancellationToken.None);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar mensagem de {ClientId} via {Transport}",
                    e.ClientId, e.TransportName);
            }
        });
    }

    private void OnClientConnected(object? sender, TransportClientEventArgs e)
    {
        _logger.LogInformation("Cliente {ClientId} conectado via {Transport}",
            e.ClientId, e.TransportName);
    }

    private void OnClientDisconnected(object? sender, TransportClientEventArgs e)
    {
        _logger.LogInformation("Cliente {ClientId} desconectado via {Transport}",
            e.ClientId, e.TransportName);
    }

    private async Task<Message?> ProcessMessage(Message message, string clientId, string transportName)
    {
        try
        {
            return message.MessageType switch
            {
                MessageType.Pair => HandlePairMessage(message),
                MessageType.Execute => await HandleExecuteMessage(message),
                _ => null
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar mensagem do tipo {Type} de {ClientId} via {Transport}",
                message.MessageType, clientId, transportName);
            return new Message(MessageType.Error)
                .WithData("error", ex.Message);
        }
    }

    private Message HandlePairMessage(Message message)
    {
        // TODO: Implementar verificação de PIN
        return new Message(MessageType.PairSuccess);
    }

    private async Task<Message> HandleExecuteMessage(Message message)
    {
        if (!message.Data.TryGetValue("buttonId", out var buttonIdObj) || buttonIdObj == null)
        {
            return new Message(MessageType.Error)
                .WithData("error", "buttonId não fornecido");
        }

        var buttonId = buttonIdObj.ToString();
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
}






