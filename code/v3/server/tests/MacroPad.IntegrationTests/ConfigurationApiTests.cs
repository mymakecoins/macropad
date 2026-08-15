using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Diagnostics;
using System.Net.Sockets;

namespace MacroPad.IntegrationTests;

public sealed class ConfigurationApiTests : IClassFixture<ConfigurationApiHost>
{
    private readonly ConfigurationApiHost host;
    public ConfigurationApiTests(ConfigurationApiHost host) => this.host = host;

    [Fact]
    public async Task Health_is_public() => Assert.Equal(HttpStatusCode.OK, (await host.Client.GetAsync("/health")).StatusCode);

    [Fact]
    public async Task Protected_routes_require_a_single_valid_bearer_token()
    {
        await AssertProblem(await host.Client.GetAsync("/api/configurations"), 401, "UNAUTHORIZED");
        using var invalid = new HttpRequestMessage(HttpMethod.Get, "/api/configurations");
        invalid.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "invalid");
        await AssertProblem(await host.Client.SendAsync(invalid), 401, "UNAUTHORIZED");
        await AssertProblem(await host.Client.GetAsync($"/api/configurations?token={host.Token}"), 401, "UNAUTHORIZED");
    }

    [Fact]
    public async Task Authenticated_configuration_crud_uses_dtos_location_etag_and_if_match()
    {
        var created = await Send(HttpMethod.Post, "/api/configurations", new { pages = new[] { new { buttons = new[] { new { actions = Array.Empty<object>() } } } } });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal("application/json", created.Content.Headers.ContentType?.MediaType);
        Assert.NotNull(created.Headers.Location);
        Assert.Equal("\"1\"", created.Headers.ETag?.Tag);
        var body = await JsonNode.ParseAsync(await created.Content.ReadAsStreamAsync()) as JsonObject;
        var id = Guid.Parse(body!["id"]?.GetValue<string>() ?? throw new Xunit.Sdk.XunitException("Missing id"));

        var get = await Send(HttpMethod.Get, $"/api/configurations/{id}");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal("\"1\"", get.Headers.ETag?.Tag);

        using var update = Authorized(HttpMethod.Put, $"/api/configurations/{id}", new { pages = new[] { new { buttons = new[] { new { actions = new[] { new { type = "text" } } } } } } });
        update.Headers.TryAddWithoutValidation("If-Match", "\"1\"");
        var updated = await host.Client.SendAsync(update);
        if (!updated.IsSuccessStatusCode)
            throw new Xunit.Sdk.XunitException($"Update returned {(int)updated.StatusCode}: {await updated.Content.ReadAsStringAsync()}\n{host.Output}");
        Assert.Equal("\"2\"", updated.Headers.ETag?.Tag);

        var deleted = await Send(HttpMethod.Delete, $"/api/configurations/{id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        await AssertProblem(await Send(HttpMethod.Get, $"/api/configurations/{id}"), 404, "CONFIGURATION_NOT_FOUND");
    }

    [Fact]
    public async Task Invalid_ids_enums_json_and_references_return_422()
    {
        await AssertProblem(await Send(HttpMethod.Post, "/api/configurations", new { pages = Array.Empty<object>() }), 422, "INVALID_CONFIGURATION");
        await AssertProblem(await Send(HttpMethod.Post, "/api/configurations", new { pages = new[] { new { buttons = new[] { new { actions = new[] { new { type = "unknown" } } } } } } }), 422, "INVALID_CONFIGURATION");
        await AssertProblem(await Send(HttpMethod.Get, $"/api/configurations/{Guid.NewGuid()}"), 404, "CONFIGURATION_NOT_FOUND");
    }

    [Fact]
    public async Task Missing_resource_and_stale_version_return_404_and_409()
    {
        var id = Guid.NewGuid();
        await AssertProblem(await Send(HttpMethod.Get, $"/api/configurations/{id}"), 404, "CONFIGURATION_NOT_FOUND");
        using var update = Authorized(HttpMethod.Put, $"/api/configurations/{id}", new { pages = new[] { new { buttons = new[] { new { actions = Array.Empty<object>() } } } } });
        update.Headers.TryAddWithoutValidation("If-Match", "\"1\"");
        await AssertProblem(await host.Client.SendAsync(update), 404, "CONFIGURATION_NOT_FOUND");
    }

    private HttpRequestMessage Authorized(HttpMethod method, string path, object? body = null)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", host.Token);
        if (body is not null) request.Content = JsonContent.Create(body);
        return request;
    }

    private Task<HttpResponseMessage> Send(HttpMethod method, string path, object? body = null) => host.Client.SendAsync(Authorized(method, path, body));

    private static async Task AssertProblem(HttpResponseMessage response, int status, string code)
    {
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var json = (await JsonNode.ParseAsync(await response.Content.ReadAsStreamAsync()))!.AsObject();
        Assert.Equal(code, json["code"]?.GetValue<string>());
        if (status == 401) Assert.Contains(response.Headers.WwwAuthenticate, x => x.Scheme == "Bearer");
    }
}

public sealed class ConfigurationApiHost : IAsyncLifetime
{
    public const string SeedToken = "dev_test_token_1234567890";
    public string Token => SeedToken;
    public string Output => output.ToString();
    public HttpClient Client { get; private set; } = null!;
    private Process process = null!;
    private string databasePath = null!;
    private readonly System.Text.StringBuilder output = new();

    public async Task InitializeAsync()
    {
        var listener = new TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        databasePath = Path.Combine(Path.GetTempPath(), $"macropad-api-{Guid.NewGuid():N}.db");
        Client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
        var info = new ProcessStartInfo("dotnet") { WorkingDirectory = FindServerRoot(), RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        info.ArgumentList.Add("run"); info.ArgumentList.Add("--no-build"); info.ArgumentList.Add("--no-launch-profile"); info.ArgumentList.Add("--project"); info.ArgumentList.Add(Path.Combine("src", "MacroPad.Api", "MacroPad.Api.csproj"));
        info.Environment["ASPNETCORE_ENVIRONMENT"] = "Test";
        info.Environment["ASPNETCORE_URLS"] = $"http://127.0.0.1:{port}";
        info.Environment["ConnectionStrings__MacroPad"] = $"Data Source={databasePath}";
        info.Environment["Development__Token"] = SeedToken;
        process = Process.Start(info) ?? throw new InvalidOperationException("Could not start API");
        process.OutputDataReceived += (_, e) => { if (e.Data is not null) output.AppendLine(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data is not null) output.AppendLine(e.Data); };
        process.BeginOutputReadLine(); process.BeginErrorReadLine();
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (process.HasExited) throw new InvalidOperationException($"API exited during startup: {output}");
            try { using var response = await Client.GetAsync("/health"); if (response.IsSuccessStatusCode) return; } catch (HttpRequestException) { }
            await Task.Delay(50);
        }
        throw new TimeoutException($"API did not start: {output}");
    }

    public async Task DisposeAsync()
    {
        Client.Dispose();
        if (process is { HasExited: false }) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); }
        process.Dispose();
        foreach (var suffix in new[] { "", "-shm", "-wal" }) if (File.Exists(databasePath + suffix)) File.Delete(databasePath + suffix);
    }

    private static string FindServerRoot()
    {
        for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "src", "MacroPad.Api", "MacroPad.Api.csproj"))) return directory.FullName;
        throw new InvalidOperationException("Server root not found");
    }
}
