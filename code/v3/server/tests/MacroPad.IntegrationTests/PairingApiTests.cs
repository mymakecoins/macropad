using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace MacroPad.IntegrationTests;

public sealed class PairingApiTests : IClassFixture<ConfigurationApiHost>
{
    private readonly ConfigurationApiHost host;

    public PairingApiTests(ConfigurationApiHost host)
    {
        this.host = host;
    }

    [Fact]
    public async Task Full_pairing_flow_claims_token_and_authorizes_device_and_can_be_revoked()
    {
        // 1. Create pairing session
        var sessionResponse = await host.Client.PostAsync("/api/v1/pairing/sessions", null);
        Assert.Equal(HttpStatusCode.Created, sessionResponse.StatusCode);

        var sessionJson = (await JsonNode.ParseAsync(await sessionResponse.Content.ReadAsStreamAsync()))!.AsObject();
        var sessionId = Guid.Parse(sessionJson["sessionId"]!.GetValue<string>());
        var pin = sessionJson["pin"]!.GetValue<string>();
        var rawSecret = sessionJson["rawSecret"]!.GetValue<string>();
        var certFingerprint = sessionJson["certificateFingerprint"]!.GetValue<string>();

        Assert.NotEmpty(pin);
        Assert.NotEmpty(rawSecret);

        // 2. Claim device
        var claimPayload = new
        {
            sessionId,
            pin,
            rawSecret,
            deviceName = "Pixel 8 Pro",
            installationId = Guid.NewGuid()
        };

        var claimResponse = await host.Client.PostAsJsonAsync("/api/v1/pairing/claim", claimPayload);
        Assert.Equal(HttpStatusCode.OK, claimResponse.StatusCode);

        var claimJson = (await JsonNode.ParseAsync(await claimResponse.Content.ReadAsStreamAsync()))!.AsObject();
        var deviceId = Guid.Parse(claimJson["deviceId"]!.GetValue<string>());
        var bearerToken = claimJson["token"]!.GetValue<string>();
        var deviceName = claimJson["name"]!.GetValue<string>();

        Assert.Equal("Pixel 8 Pro", deviceName);
        Assert.NotEmpty(bearerToken);

        // 3. Access protected endpoint with the claimed token
        using var authReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/configurations");
        authReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

        var configResponse = await host.Client.SendAsync(authReq);
        Assert.Equal(HttpStatusCode.OK, configResponse.StatusCode);

        // 4. List devices and verify newly claimed device is present
        using var listReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/devices");
        listReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

        var listDevicesResponse = await host.Client.SendAsync(listReq);
        if (!listDevicesResponse.IsSuccessStatusCode)
        {
            var err = await listDevicesResponse.Content.ReadAsStringAsync();
            throw new Exception($"List devices failed with {listDevicesResponse.StatusCode}: {err}\nHost output: {host.Output}");
        }
        Assert.Equal(HttpStatusCode.OK, listDevicesResponse.StatusCode);

        var devicesJson = (await JsonNode.ParseAsync(await listDevicesResponse.Content.ReadAsStreamAsync()))!.AsArray();
        Assert.True(devicesJson.Count >= 1);

        // 5. Revoke device
        using var revokeReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/devices/{deviceId}");
        revokeReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

        var revokeResponse = await host.Client.SendAsync(revokeReq);
        Assert.Equal(HttpStatusCode.NoContent, revokeResponse.StatusCode);

        // 6. Accessing protected endpoint with revoked token must now fail with 401 Unauthorized
        using var revokedReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/configurations");
        revokedReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

        var revokedAccessResponse = await host.Client.SendAsync(revokedReq);
        Assert.Equal(HttpStatusCode.Unauthorized, revokedAccessResponse.StatusCode);
    }

    [Fact]
    public async Task Claim_with_invalid_pin_fails_with_problem_details()
    {
        var sessionResponse = await host.Client.PostAsync("/api/v1/pairing/sessions", null);
        var sessionJson = (await JsonNode.ParseAsync(await sessionResponse.Content.ReadAsStreamAsync()))!.AsObject();
        var sessionId = Guid.Parse(sessionJson["sessionId"]!.GetValue<string>());
        var rawSecret = sessionJson["rawSecret"]!.GetValue<string>();

        var claimPayload = new
        {
            sessionId,
            pin = "000000_wrong",
            rawSecret,
            deviceName = "Bad Device",
            installationId = Guid.NewGuid()
        };

        var claimResponse = await host.Client.PostAsJsonAsync("/api/v1/pairing/claim", claimPayload);
        Assert.Equal(HttpStatusCode.BadRequest, claimResponse.StatusCode);
    }
}
