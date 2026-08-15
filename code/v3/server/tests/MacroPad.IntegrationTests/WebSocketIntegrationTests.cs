using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MacroPad.IntegrationTests;

public sealed class WebSocketIntegrationTests : IClassFixture<ConfigurationApiHost>
{
    private readonly ConfigurationApiHost host;

    public WebSocketIntegrationTests(ConfigurationApiHost host)
    {
        this.host = host;
    }

    [Fact]
    public async Task Unauthenticated_websocket_connection_is_rejected()
    {
        var wsUri = new Uri(host.Client.BaseAddress!.ToString().Replace("http://", "ws://") + "ws/v1");

        using var ws = new ClientWebSocket();
        var connectTask = ws.ConnectAsync(wsUri, CancellationToken.None);

        await Assert.ThrowsAnyAsync<Exception>(() => connectTask);
    }

    [Fact]
    public async Task Authenticated_websocket_can_ping_pong_and_execute_macro_with_event_stream()
    {
        // 1. Create a pairing session & claim device to get a valid token
        var sessionRes = await host.Client.PostAsync("/api/v1/pairing/sessions", null);
        var sessionJson = (await JsonNode.ParseAsync(await sessionRes.Content.ReadAsStreamAsync()))!.AsObject();
        var sessionId = Guid.Parse(sessionJson["sessionId"]!.GetValue<string>());
        var pin = sessionJson["pin"]!.GetValue<string>();
        var rawSecret = sessionJson["rawSecret"]!.GetValue<string>();

        var claimRes = await host.Client.PostAsJsonAsync("/api/v1/pairing/claim", new
        {
            sessionId,
            pin,
            rawSecret,
            deviceName = "WS Test Device",
            installationId = Guid.NewGuid()
        });
        var claimJson = (await JsonNode.ParseAsync(await claimRes.Content.ReadAsStreamAsync()))!.AsObject();
        var token = claimJson["token"]!.GetValue<string>();

        // 2. Create a test configuration with a macro
        using var configReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/configurations");
        configReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        configReq.Content = JsonContent.Create(new
        {
            pages = new[]
            {
                new
                {
                    buttons = new[]
                    {
                        new
                        {
                            actions = new[]
                            {
                                new { type = "text" }
                            }
                        }
                    }
                }
            }
        });

        var configRes = await host.Client.SendAsync(configReq);
        if (!configRes.IsSuccessStatusCode)
        {
            var err = await configRes.Content.ReadAsStringAsync();
            throw new Exception($"Create config failed with {configRes.StatusCode}: {err}\nHost output: {host.Output}");
        }
        Assert.True(configRes.IsSuccessStatusCode);
        var configJson = (await JsonNode.ParseAsync(await configRes.Content.ReadAsStreamAsync()))!.AsObject();
        var macroId = Guid.Parse(configJson["id"]!.GetValue<string>());

        // 3. Connect to WebSocket with token
        var wsUri = new Uri(host.Client.BaseAddress!.ToString().Replace("http://", "ws://") + $"ws/v1?token={token}");

        using var ws = new ClientWebSocket();
        await ws.ConnectAsync(wsUri, CancellationToken.None);
        Assert.Equal(WebSocketState.Open, ws.State);

        // 4. Send ping
        await SendJsonAsync(ws, new { type = "ping" });
        var pingResponse = await ReceiveJsonAsync(ws);
        Assert.Equal("pong", pingResponse["type"]?.GetValue<string>());

        // 5. Send execute_macro
        var requestId = Guid.NewGuid();
        await SendJsonAsync(ws, new
        {
            type = "execute_macro",
            requestId = requestId,
            macroId = macroId
        });

        // 6. Receive streamed events
        var receivedStates = new List<string>();
        for (int i = 0; i < 5; i++)
        {
            var eventJson = await ReceiveJsonAsync(ws);
            if (eventJson["type"]?.GetValue<string>() == "execution_state_changed")
            {
                Assert.Equal(requestId.ToString(), eventJson["requestId"]?.GetValue<string>());
                var state = eventJson["state"]?.GetValue<string>()!;
                receivedStates.Add(state);
                if (state == "Completed")
                {
                    break;
                }
            }
        }

        Assert.Contains("Accepted", receivedStates);
        Assert.Contains("Completed", receivedStates);

        await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
    }

    private static async Task SendJsonAsync<T>(ClientWebSocket ws, T payload)
    {
        var json = JsonSerializer.Serialize(payload);
        var bytes = Encoding.UTF8.GetBytes(json);
        await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
    }

    private static async Task<JsonObject> ReceiveJsonAsync(ClientWebSocket ws)
    {
        var buffer = new byte[4096];
        var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
        var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
        return (JsonNode.Parse(json) as JsonObject)!;
    }
}
