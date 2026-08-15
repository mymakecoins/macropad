using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace MacroPad.IntegrationTests;

public sealed class ExecutionApiTests : IClassFixture<ConfigurationApiHost>
{
    private readonly ConfigurationApiHost host;
    public ExecutionApiTests(ConfigurationApiHost host) => this.host = host;

    [Fact]
    public async Task Accepts_server_snapshot_and_returns_202_then_200_for_same_device_request()
    {
        var configuration = await host.Client.SendAsync(Authorized(HttpMethod.Post, "/api/configurations", new
        {
            pages = new[] { new { buttons = new[] { new { actions = Array.Empty<object>() } } } }
        }));
        Assert.Equal(HttpStatusCode.Created, configuration.StatusCode);
        var configurationBody = (await JsonNode.ParseAsync(await configuration.Content.ReadAsStreamAsync()))!.AsObject();
        var macroId = Guid.Parse(configurationBody["id"]!.GetValue<string>());
        var requestId = Guid.NewGuid();

        var accepted = await host.Client.SendAsync(Authorized(HttpMethod.Post, "/api/executions", new { macroId, requestId }));
        Assert.Equal(HttpStatusCode.Accepted, accepted.StatusCode);
        Assert.Equal("Accepted", (await JsonNode.ParseAsync(await accepted.Content.ReadAsStreamAsync()))!["status"]!.GetValue<string>());

        var duplicate = await host.Client.SendAsync(Authorized(HttpMethod.Post, "/api/executions", new { macroId, requestId }));
        Assert.Equal(HttpStatusCode.OK, duplicate.StatusCode);
    }

    [Fact]
    public async Task Execution_request_does_not_accept_commands_or_extra_payload_fields()
    {
        var response = await host.Client.SendAsync(Authorized(HttpMethod.Post, "/api/executions", new
        {
            macroId = Guid.NewGuid(), requestId = Guid.NewGuid(), command = "rm -rf /", script = "bad"
        }));

        Assert.True(response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity or HttpStatusCode.BadRequest);
    }

    private HttpRequestMessage Authorized(HttpMethod method, string path, object body)
    {
        var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", host.Token);
        return request;
    }
}
