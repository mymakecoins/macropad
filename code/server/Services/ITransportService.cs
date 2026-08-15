using MacroPadServer.Models;

namespace MacroPadServer.Services;

/// <summary>
/// Interface para serviços de transporte de comunicação (WebSocket, USB Serial, etc.)
/// </summary>
public interface ITransportService
{
    /// <summary>
    /// Nome do transporte (ex: "WebSocket", "USB Serial")
    /// </summary>
    string TransportName { get; }

    /// <summary>
    /// Indica se o transporte está ativo e escutando conexões
    /// </summary>
    bool IsActive { get; }

    /// <summary>
    /// Número de clientes conectados através deste transporte
    /// </summary>
    int ConnectedClientsCount { get; }

    /// <summary>
    /// Evento disparado quando uma mensagem é recebida de um cliente
    /// </summary>
    event EventHandler<TransportMessageEventArgs>? MessageReceived;

    /// <summary>
    /// Evento disparado quando um cliente se conecta
    /// </summary>
    event EventHandler<TransportClientEventArgs>? ClientConnected;

    /// <summary>
    /// Evento disparado quando um cliente se desconecta
    /// </summary>
    event EventHandler<TransportClientEventArgs>? ClientDisconnected;

    /// <summary>
    /// Inicia o serviço de transporte
    /// </summary>
    Task StartAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Para o serviço de transporte
    /// </summary>
    Task StopAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Envia uma mensagem para um cliente específico
    /// </summary>
    /// <param name="clientId">ID do cliente</param>
    /// <param name="message">Mensagem a ser enviada</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    /// <returns>True se a mensagem foi enviada com sucesso</returns>
    Task<bool> SendMessageAsync(string clientId, Message message, CancellationToken cancellationToken);

    /// <summary>
    /// Envia uma mensagem para todos os clientes conectados
    /// </summary>
    /// <param name="message">Mensagem a ser enviada</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    Task BroadcastMessageAsync(Message message, CancellationToken cancellationToken);
}

/// <summary>
/// Argumentos do evento de mensagem recebida
/// </summary>
public class TransportMessageEventArgs : EventArgs
{
    public string ClientId { get; }
    public Message Message { get; }
    public string TransportName { get; }

    public TransportMessageEventArgs(string clientId, Message message, string transportName)
    {
        ClientId = clientId;
        Message = message;
        TransportName = transportName;
    }
}

/// <summary>
/// Argumentos do evento de cliente conectado/desconectado
/// </summary>
public class TransportClientEventArgs : EventArgs
{
    public string ClientId { get; }
    public string TransportName { get; }

    public TransportClientEventArgs(string clientId, string transportName)
    {
        ClientId = clientId;
        TransportName = transportName;
    }
}






