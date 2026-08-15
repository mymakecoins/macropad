using System.Diagnostics;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;

namespace MacroPad.Infrastructure.Execution;

public sealed class FakeInputExecutor(IExecutionSink sink) : IInputExecutor
{
    public async Task<ExecutionResult> ExecuteAsync(MacroSnapshot snapshot, MacroPad.Application.Execution.ExecutionContext context, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        foreach (var action in snapshot.Configuration.Pages.SelectMany(x => x.Buttons).SelectMany(x => x.Actions))
        {
            if (action.Type is "actions" or "command" or "script")
                throw new InvalidOperationException($"Action type '{action.Type}' is not accepted by the execution API.");

            await sink.SendAsync(new InputExecutionMetadata(context.DeviceId, context.RequestId, context.MacroId, action.Type), ct);
        }

        return ExecutionResult.Succeeded(stopwatch.Elapsed);
    }
}
