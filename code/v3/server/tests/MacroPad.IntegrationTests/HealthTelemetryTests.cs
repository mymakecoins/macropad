using System.Net;
using System.Text.Json.Nodes;
using Xunit;

namespace MacroPad.IntegrationTests;

public sealed class HealthTelemetryTests : IClassFixture<ConfigurationApiHost>
{
    private readonly ConfigurationApiHost host;

    public HealthTelemetryTests(ConfigurationApiHost host)
    {
        this.host = host;
    }

    [Fact]
    public async Task Health_Endpoint_Returns_Public_Anonymous_Telemetry_Payload()
    {
        var response = await host.Client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = (await JsonNode.ParseAsync(await response.Content.ReadAsStreamAsync()))!.AsObject();

        Assert.Equal("ok", json["status"]?.GetValue<string>());
        Assert.Equal("macropad-v3-server", json["service"]?.GetValue<string>());
        Assert.Equal("3.0.0", json["version"]?.GetValue<string>());
        Assert.True(json["uptimeSeconds"]?.GetValue<double>() >= 0);

        Assert.NotNull(json["session"]);
        Assert.NotNull(json["session"]!["sessionType"]);

        Assert.NotNull(json["queue"]);
        Assert.NotNull(json["queue"]!["currentDepth"]);

        Assert.NotNull(json["database"]);
        Assert.True(json["database"]!["canConnect"]?.GetValue<bool>());

        Assert.NotNull(json["dataRetention"]);
        Assert.True(json["dataRetention"]!["enabled"]?.GetValue<bool>());
    }
}
