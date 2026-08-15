using System.Net;
using System.Text.Json.Nodes;
using Xunit;

namespace MacroPad.IntegrationTests;

public sealed class HealthTelemetryGauntletTests : IClassFixture<ConfigurationApiHost>
{
    private readonly ConfigurationApiHost host;

    public HealthTelemetryGauntletTests(ConfigurationApiHost host)
    {
        this.host = host;
    }

    [Fact]
    public async Task Gauntlet_Redaction_Sanitizes_All_Sensitive_Tokens_And_Secrets_From_Health()
    {
        var response = await host.Client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var rawString = await response.Content.ReadAsStringAsync();

        // Sensitive data redaction verification (RF-022)
        Assert.DoesNotContain("token", rawString, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret", rawString, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pin", rawString, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", rawString, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ConnectionString", rawString, StringComparison.OrdinalIgnoreCase);
    }
}
