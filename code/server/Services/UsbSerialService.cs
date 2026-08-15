using System.Collections.Concurrent;
using System.IO.Ports;
using System.Text;
using System.Text.Json;
using MacroPadServer.Models;
using MacroPadServer.Utils;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MacroPadServer.Services;

public class UsbSerialService : BackgroundService, ITransportService
{
    private const int DefaultBaudRate = 115200;
    private const int DataBits = 8;
    private const StopBits DefaultStopBits = StopBits.One;
    private const Parity DefaultParity = Parity.None;
    private const int ReadTimeout = 5000;
    private const int WriteTimeout = 5000;
    private const char MessageDelimiter = '\n';

    private readonly ILogger<UsbSerialService> _logger;
    private readonly MacroEngine _macroEngine;
    private readonly ConcurrentDictionary<string, SerialPort> _clients;
    private readonly string? _portName;
    private readonly int _baudRate;
    private bool _isActive;
    private SerialPort? _serialPort;
    private readonly StringBuilder _messageBuffer = new();

    public UsbSerialService(
        ILogger<UsbSerialService> logger,
        MacroEngine macroEngine)
        : this(logger, macroEngine, null, DefaultBaudRate)
    {
    }

    public UsbSerialService(
        ILogger<UsbSerialService> logger,
        MacroEngine macroEngine,
        string? portName,
        int baudRate = DefaultBaudRate)
    {
        _logger = logger;
        _macroEngine = macroEngine;
        _clients = new ConcurrentDictionary<string, SerialPort>();
        _portName = portName;
        _baudRate = baudRate;
        _isActive = false;
    }

    public string TransportName => "USB Serial";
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
        CloseSerialPort();
        return Task.CompletedTask;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Se uma porta específica foi configurada, usar ela
        if (!string.IsNullOrEmpty(_portName))
        {
            await TryConnectToPort(_portName, stoppingToken);
            return;
        }

        // Caso contrário, tentar detectar automaticamente
        await AutoDetectAndConnect(stoppingToken);
    }

    private async Task AutoDetectAndConnect(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested && !_isActive)
        {
            try
            {
                var availablePorts = SerialPort.GetPortNames();
                _logger.LogInformation("Portas seriais disponíveis: {Ports}", string.Join(", ", availablePorts));

                foreach (var portName in availablePorts)
                {
                    if (stoppingToken.IsCancellationRequested)
                        break;

                    if (await TryConnectToPort(portName, stoppingToken))
                    {
                        return; // Conectado com sucesso
                    }

                    // Aguardar um pouco antes de tentar a próxima porta
                    await Task.Delay(1000, stoppingToken);
                }

                // Se não encontrou nenhuma porta, aguardar antes de tentar novamente
                if (!_isActive)
                {
                    _logger.LogDebug("Nenhuma porta serial disponível. Tentando novamente em 5 segundos...");
                    await Task.Delay(5000, stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao detectar portas seriais");
                await Task.Delay(5000, stoppingToken);
            }
        }
    }

    private async Task<bool> TryConnectToPort(string portName, CancellationToken stoppingToken)
    {
        try
        {
            _logger.LogInformation("Tentando conectar à porta serial: {PortName}", portName);

            var serialPort = new SerialPort(portName)
            {
                BaudRate = _baudRate,
                DataBits = DataBits,
                StopBits = DefaultStopBits,
                Parity = DefaultParity,
                ReadTimeout = ReadTimeout,
                WriteTimeout = WriteTimeout,
                DtrEnable = true,
                RtsEnable = true
            };

            serialPort.DataReceived += OnDataReceived;
            serialPort.ErrorReceived += OnErrorReceived;

            serialPort.Open();

            if (serialPort.IsOpen)
            {
                _serialPort = serialPort;
                _isActive = true;
                var clientId = Guid.NewGuid().ToString();
                _clients.TryAdd(clientId, serialPort);

                _logger.LogInformation("Conectado à porta serial {PortName} com cliente {ClientId}", portName, clientId);

                // Disparar evento de cliente conectado
                ClientConnected?.Invoke(this, new TransportClientEventArgs(clientId, TransportName));

                // Enviar mensagem de boas-vindas
                var welcomeMessage = new Message(MessageType.Status)
                    .WithData("status", "connected");
                await SendMessageAsync(clientId, welcomeMessage, stoppingToken);

                // Manter conexão ativa
                await MonitorConnection(serialPort, clientId, stoppingToken);
                return true;
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning("Acesso negado à porta {PortName}: {Error}", portName, ex.Message);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Porta {PortName} inválida: {Error}", portName, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Porta {PortName} já está em uso: {Error}", portName, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao conectar à porta {PortName}", portName);
        }

        return false;
    }

    private async Task MonitorConnection(SerialPort serialPort, string clientId, CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested && _isActive && serialPort.IsOpen)
            {
                await Task.Delay(1000, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal quando o serviço está sendo parado
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao monitorar conexão serial {ClientId}", clientId);
        }
        finally
        {
            if (_clients.TryRemove(clientId, out _))
            {
                _logger.LogInformation("Cliente desconectado: {ClientId}", clientId);
                ClientDisconnected?.Invoke(this, new TransportClientEventArgs(clientId, TransportName));
            }

            if (serialPort.IsOpen)
            {
                try
                {
                    serialPort.Close();
                }
                catch { }
            }

            _isActive = false;
        }
    }

    private void OnDataReceived(object sender, SerialDataReceivedEventArgs e)
    {
        if (sender is not SerialPort serialPort || !serialPort.IsOpen)
            return;

        try
        {
            var data = serialPort.ReadExisting();
            _messageBuffer.Append(data);

            // Processar mensagens completas (separadas por delimitador)
            var bufferContent = _messageBuffer.ToString();
            var messages = bufferContent.Split(MessageDelimiter, StringSplitOptions.RemoveEmptyEntries);

            // Manter mensagem incompleta no buffer
            _messageBuffer.Clear();
            if (bufferContent.EndsWith(MessageDelimiter))
            {
                // Todas as mensagens foram processadas
            }
            else if (messages.Length > 0)
            {
                // Última mensagem pode estar incompleta
                _messageBuffer.Append(messages[messages.Length - 1]);
            }

            // Processar mensagens completas
            for (int i = 0; i < messages.Length - (bufferContent.EndsWith(MessageDelimiter) ? 0 : 1); i++)
            {
                var messageText = messages[i].Trim();
                if (string.IsNullOrEmpty(messageText))
                    continue;

                ProcessReceivedMessage(messageText, serialPort);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar dados recebidos da porta serial");
        }
    }

    private void ProcessReceivedMessage(string messageText, SerialPort serialPort)
    {
        try
        {
            var message = ParseMessage(messageText);
            if (message == null)
            {
                _logger.LogWarning("Mensagem inválida recebida: {Message}", messageText);
                return;
            }

            // Encontrar o clientId associado a esta porta
            var clientId = _clients.FirstOrDefault(kvp => kvp.Value == serialPort).Key;
            if (string.IsNullOrEmpty(clientId))
            {
                _logger.LogWarning("Cliente não encontrado para porta serial");
                return;
            }

            // Disparar evento de mensagem recebida
            MessageReceived?.Invoke(this, new TransportMessageEventArgs(clientId, message, TransportName));

            // Processar mensagem localmente (manter compatibilidade)
            _ = Task.Run(async () =>
            {
                try
                {
                    var response = await HandleMessage(message, clientId);
                    if (response != null)
                    {
                        await SendMessageAsync(clientId, response, CancellationToken.None);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro ao processar mensagem localmente");
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar mensagem recebida");
        }
    }

    private Message? ParseMessage(string messageText)
    {
        try
        {
            var message = JsonSerializer.Deserialize<Message>(messageText, JsonOptions.Default);
            
            if (message == null)
            {
                return null;
            }

            // Extrair propriedades extras do JSON
            var jsonDoc = JsonDocument.Parse(messageText);
            var root = jsonDoc.RootElement;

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

    private async Task<Message?> HandleMessage(Message message, string clientId)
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
            _logger.LogError(ex, "Erro ao processar mensagem do tipo {Type}", message.MessageType);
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

    private void OnErrorReceived(object sender, SerialErrorReceivedEventArgs e)
    {
        _logger.LogWarning("Erro na porta serial: {Error}", e.EventType);
    }

    private void CloseSerialPort()
    {
        if (_serialPort != null && _serialPort.IsOpen)
        {
            try
            {
                _serialPort.DataReceived -= OnDataReceived;
                _serialPort.ErrorReceived -= OnErrorReceived;
                _serialPort.Close();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao fechar porta serial");
            }
        }

        foreach (var client in _clients.Values.ToList())
        {
            try
            {
                if (client.IsOpen)
                {
                    client.Close();
                }
            }
            catch { }
        }

        _clients.Clear();
    }

    public Task<bool> SendMessageAsync(string clientId, Message message, CancellationToken cancellationToken)
    {
        if (!_clients.TryGetValue(clientId, out var serialPort))
        {
            return Task.FromResult(false);
        }

        if (!serialPort.IsOpen)
        {
            return Task.FromResult(false);
        }

        try
        {
            var json = JsonSerializer.Serialize(message, JsonOptions.Default);
            var data = Encoding.UTF8.GetBytes(json + MessageDelimiter);
            serialPort.Write(data, 0, data.Length);
            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao enviar mensagem para cliente {ClientId}", clientId);
            return Task.FromResult(false);
        }
    }

    public Task BroadcastMessageAsync(Message message, CancellationToken cancellationToken)
    {
        var tasks = _clients.Keys.Select(clientId => SendMessageAsync(clientId, message, cancellationToken));
        return Task.WhenAll(tasks);
    }

    public override void Dispose()
    {
        CloseSerialPort();
        _serialPort?.Dispose();
        base.Dispose();
    }
}

