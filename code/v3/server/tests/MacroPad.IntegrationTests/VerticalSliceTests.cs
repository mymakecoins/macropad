using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json.Nodes;
using MacroPad.Application.Execution;
using MacroPad.Domain.Configuration;
using MacroPad.Infrastructure.Execution;
using Microsoft.Data.Sqlite;

namespace MacroPad.IntegrationTests;

public sealed class VerticalSliceTests : IClassFixture<ConfigurationApiHost>
{
    private readonly ConfigurationApiHost host;

    public VerticalSliceTests(ConfigurationApiHost host) => this.host = host;

    [Fact]
    public async Task Seed_rest_configuration_execution_terminal_status_snapshot_and_idempotency_work_together()
    {
        Assert.NotNull(host.Token);
        Assert.NotEqual(string.Empty, host.Token);

        var create = new HttpRequestMessage(HttpMethod.Post, "/api/configurations")
        {
            Content = JsonContent.Create(new
            {
                pages = new[]
                {
                    new
                    {
                        buttons = new[]
                        {
                            new { actions = new[] { new { type = MacroActionTypes.Text } } }
                        }
                    }
                }
            })
        };
        create.Headers.Authorization = new AuthenticationHeaderValue("Bearer", host.Token);

        using var created = await host.Client.SendAsync(create);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var createdBody = (await JsonNode.ParseAsync(await created.Content.ReadAsStreamAsync()))!.AsObject();
        var macroId = Guid.Parse(createdBody["id"]!.GetValue<string>());
        var requestId = Guid.NewGuid();

        using var execute = new HttpRequestMessage(HttpMethod.Post, "/api/executions")
        {
            Content = JsonContent.Create(new { macroId, requestId })
        };
        execute.Headers.Authorization = new AuthenticationHeaderValue("Bearer", host.Token);

        using var accepted = await host.Client.SendAsync(execute);
        Assert.Equal(HttpStatusCode.Accepted, accepted.StatusCode);
        Assert.Equal("Accepted", (await JsonNode.ParseAsync(await accepted.Content.ReadAsStreamAsync()))!["status"]!.GetValue<string>());

        var terminal = await WaitForTerminalStatusAsync(macroId, requestId);
        Assert.Equal(2, terminal.Status);
        Assert.Equal(macroId, terminal.MacroId);
        Assert.Equal(1, terminal.ActionCount);

        var snapshot = new MacroSnapshot(
            macroId,
            new MacroPadConfiguration([
                new MacroPage([
                    new MacroButton([new MacroAction(MacroActionTypes.Text)])
                ])
            ]));
        var sink = new FakeExecutionSink();
        var executor = new FakeInputExecutor(sink);
        await executor.ExecuteAsync(snapshot, new MacroPad.Application.Execution.ExecutionContext(terminal.DeviceId, requestId, macroId), CancellationToken.None);
        Assert.Single(sink.Calls);
        Assert.Equal(macroId, sink.Calls.Single().MacroId);
        Assert.Equal(MacroActionTypes.Text, sink.Calls.Single().ActionType);

        using var duplicate = new HttpRequestMessage(HttpMethod.Post, "/api/executions")
        {
            Content = JsonContent.Create(new { macroId, requestId })
        };
        duplicate.Headers.Authorization = new AuthenticationHeaderValue("Bearer", host.Token);

        using var duplicateResponse = await host.Client.SendAsync(duplicate);
        Assert.Equal(HttpStatusCode.OK, duplicateResponse.StatusCode);
        var afterDuplicate = await ReadExecutionAsync(terminal.DeviceId, requestId);
        Assert.Equal(terminal.Id, afterDuplicate.Id);
        Assert.Equal(terminal.Status, afterDuplicate.Status);
    }

    private async Task<ExecutionRow> WaitForTerminalStatusAsync(Guid macroId, Guid requestId)
    {
        var last = new ExecutionRow(Guid.Empty, Guid.Empty, Guid.Empty, Guid.Empty, -1, 0);
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var row = await ReadExecutionAsync(requestId);
            last = row;
            if (row.RequestId == requestId && row.MacroId == macroId && row.Status is 2 or 3 or 4 or 5)
                return row;
            await Task.Delay(50);
        }

        throw new TimeoutException($"Execution did not reach a terminal status. Last row: {last}. Host output: {host.Output}");
    }

    private async Task<ExecutionRow> ReadExecutionAsync(Guid requestId) =>
        await ReadExecutionAsync(Guid.Empty, requestId);

    private async Task<ExecutionRow> ReadExecutionAsync(Guid deviceId, Guid requestId)
    {
        var databasePath = typeof(ConfigurationApiHost)
            .GetField("databasePath", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(host) as string;
        await using var connection = new SqliteConnection($"Data Source={databasePath}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, DeviceId, RequestId, MacroId, Status, (SELECT COUNT(*) FROM actions a JOIN buttons b ON b.Id = a.ButtonId JOIN pages p ON p.Id = b.PageId WHERE p.ConfigurationId = e.MacroId) FROM executions e ORDER BY AcceptedAt DESC LIMIT 1";
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return new ExecutionRow(Guid.Empty, deviceId, Guid.Empty, Guid.Empty, -1, 0);
        return new ExecutionRow(
            reader.GetGuid(0), reader.GetGuid(1), reader.GetGuid(2), reader.GetGuid(3), reader.GetInt32(4), reader.GetInt32(5));
    }

    private sealed record ExecutionRow(Guid Id, Guid DeviceId, Guid RequestId, Guid MacroId, int Status, int ActionCount);
}
