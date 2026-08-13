using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MacroPad.Api.ApiContracts;
using MacroPad.Application.Execution;
using MacroPad.Domain.Configuration;
using MacroPad.Infrastructure.Execution;

namespace MacroPad.IntegrationTests;

public sealed class RedactionTests : IClassFixture<ConfigurationApiHost>
{
    private const string Marker = "TASK7-SECRET-TEXT-3D72E1A9";
    private readonly ConfigurationApiHost host;

    public RedactionTests(ConfigurationApiHost host) => this.host = host;

    [Fact]
    public async Task Text_action_payload_is_not_exposed_by_responses_problem_details_logs_or_fake_sink()
    {
        var response = await host.Client.SendAsync(Authorized(HttpMethod.Post, "/api/configurations", new
        {
            pages = new[] { new { buttons = new[] { new { actions = new[] { new { type = "text", payload = new { text = Marker } } } } } } }
        }));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var responseBody = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(Marker, responseBody, StringComparison.Ordinal);
        var id = JsonDocument.Parse(responseBody).RootElement.GetProperty("id").GetGuid();

        using var invalidUpdate = Authorized(HttpMethod.Put, $"/api/configurations/{id}", new
        {
            pages = new[] { new { buttons = new[] { new { actions = new[] { new { type = "text", payload = new { text = Marker } } } } } } }
        });
        invalidUpdate.Headers.TryAddWithoutValidation("If-Match", "not-a-version");
        var problem = await host.Client.SendAsync(invalidUpdate);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, problem.StatusCode);
        Assert.DoesNotContain(Marker, await problem.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        var input = "{\"pages\":[{\"buttons\":[{\"actions\":[{\"type\":\"text\",\"payload\":{\"text\":\"" + Marker + "\"}}]}]}]}";
        var dto = JsonSerializer.Deserialize<ConfigurationDto>(input, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new Xunit.Sdk.XunitException("Configuration was not deserialized.");
        var sink = new FakeExecutionSink();
        await new FakeInputExecutor(sink).ExecuteAsync(
            new MacroSnapshot(Guid.NewGuid(), ConfigurationDtoMapper.ToDomain(dto)),
            new MacroPad.Application.Execution.ExecutionContext(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()),
            CancellationToken.None);
        Assert.DoesNotContain(Marker, JsonSerializer.Serialize(sink.Calls), StringComparison.Ordinal);
        Assert.DoesNotContain(Marker, host.Output, StringComparison.Ordinal);
    }

    private HttpRequestMessage Authorized(HttpMethod method, string path, object body)
    {
        var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", host.Token);
        return request;
    }
}
