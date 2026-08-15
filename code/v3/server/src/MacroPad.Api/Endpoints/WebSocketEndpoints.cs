using System.Net.WebSockets;
using MacroPad.Api.WebSockets;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;
using MacroPad.Infrastructure.Security;

namespace MacroPad.Api.Endpoints;

public static class WebSocketEndpoints
{
    public static void MapWebSocketEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.Map("/ws/v1", HandleWebSocketAsync).AllowAnonymous();
        endpoints.Map("/ws", HandleWebSocketAsync).AllowAnonymous();
    }

    private static async Task HandleWebSocketAsync(
        HttpContext context,
        IDeviceTokenStore tokenStore,
        TokenHasher hasher,
        IExecutionEventSubscriber eventSubscriber,
        RequestExecutionHandler executionHandler)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        string? token = null;

        if (context.Request.Headers.TryGetValue("Authorization", out var authValues) && authValues.Count > 0)
        {
            var header = authValues[0];
            if (!string.IsNullOrWhiteSpace(header) && header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                token = header["Bearer ".Length..].Trim();
            }
        }

        if (string.IsNullOrWhiteSpace(token) && context.Request.Query.TryGetValue("token", out var queryToken))
        {
            token = queryToken.ToString().Trim();
        }

        if (string.IsNullOrWhiteSpace(token) && context.Request.Query.TryGetValue("ticket", out var queryTicket))
        {
            token = queryTicket.ToString().Trim();
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        string hash;
        try
        {
            hash = hasher.Hash(token);
        }
        catch
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        var device = await tokenStore.FindByTokenHashAsync(hash, context.RequestAborted);
        if (device is null || device.IsRevoked)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        using var webSocket = await context.WebSockets.AcceptWebSocketAsync();
        await WebSocketHandler.HandleAsync(
            webSocket,
            device,
            eventSubscriber,
            executionHandler,
            context.RequestAborted);
    }
}
