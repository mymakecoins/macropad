using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using MacroPad.Application.Access;
using MacroPad.Application.Execution;
using MacroPad.Domain.Access;

namespace MacroPad.Api.WebSockets;

public static class WebSocketHandler
{
    public static async Task HandleAsync(
        WebSocket webSocket,
        AuthorizedDevice device,
        IExecutionEventSubscriber eventSubscriber,
        RequestExecutionHandler executionHandler,
        CancellationToken ct)
    {
        var sendLock = new SemaphoreSlim(1, 1);

        using var subscription = eventSubscriber.Subscribe(async record =>
        {
            if (record.DeviceId != device.Id || webSocket.State != WebSocketState.Open)
            {
                return;
            }

            var eventPayload = new
            {
                type = "execution_state_changed",
                requestId = record.RequestId,
                macroId = record.MacroId,
                state = record.Status.ToString(),
                timestampUtc = record.CompletedAt ?? record.StartedAt ?? record.AcceptedAt,
                error = record.ErrorCode
            };

            await SendJsonAsync(webSocket, eventPayload, sendLock, CancellationToken.None);
        });

        var buffer = new byte[4096];

        while (webSocket.State == WebSocketState.Open && !ct.IsCancellationRequested)
        {
            WebSocketReceiveResult result;
            try
            {
                result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
            }
            catch
            {
                break;
            }

            if (result.MessageType == WebSocketMessageType.Close)
            {
                await webSocket.CloseAsync(
                    result.CloseStatus ?? WebSocketCloseStatus.NormalClosure,
                    result.CloseStatusDescription,
                    ct);
                break;
            }

            if (result.MessageType == WebSocketMessageType.Text)
            {
                var text = Encoding.UTF8.GetString(buffer, 0, result.Count);
                await ProcessMessageAsync(text, device, executionHandler, webSocket, sendLock, ct);
            }
        }
    }

    private static async Task ProcessMessageAsync(
        string messageText,
        AuthorizedDevice device,
        RequestExecutionHandler executionHandler,
        WebSocket webSocket,
        SemaphoreSlim sendLock,
        CancellationToken ct)
    {
        try
        {
            using var doc = JsonDocument.Parse(messageText);
            var root = doc.RootElement;

            if (!root.TryGetProperty("type", out var typeProp))
            {
                return;
            }

            var messageType = typeProp.GetString();

            if (messageType == "ping")
            {
                await SendJsonAsync(webSocket, new { type = "pong" }, sendLock, ct);
                return;
            }

            if (messageType == "execute_macro")
            {
                if (root.TryGetProperty("requestId", out var reqProp) &&
                    root.TryGetProperty("macroId", out var macroProp) &&
                    reqProp.TryGetGuid(out var requestId) &&
                    macroProp.TryGetGuid(out var macroId))
                {
                    await executionHandler.HandleAsync(device.Id, requestId, macroId, ct);
                }
            }
        }
        catch
        {
            // Ignore malformed messages to keep socket alive
        }
    }

    private static async Task SendJsonAsync<T>(
        WebSocket webSocket,
        T payload,
        SemaphoreSlim sendLock,
        CancellationToken ct)
    {
        if (webSocket.State != WebSocketState.Open)
        {
            return;
        }

        var json = JsonSerializer.Serialize(payload);
        var bytes = Encoding.UTF8.GetBytes(json);

        await sendLock.WaitAsync(ct);
        try
        {
            if (webSocket.State == WebSocketState.Open)
            {
                await webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct);
            }
        }
        finally
        {
            sendLock.Release();
        }
    }
}
