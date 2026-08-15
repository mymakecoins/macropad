using System.Diagnostics;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;

namespace MacroPad.Infrastructure.Platform.Wayland;

public sealed class WaylandInputExecutor(IWaylandPortalClient portalClient) : IInputExecutor
{
    public async Task<ExecutionResult> ExecuteAsync(MacroSnapshot snapshot, MacroPad.Application.Execution.ExecutionContext context, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();

        var session = await portalClient.AcquireSessionAsync(ct);
        if (!session.Success || string.IsNullOrEmpty(session.SessionHandle))
        {
            return ExecutionResult.Failed(session.ErrorCode ?? "WAYLAND_PERMISSION_REQUIRED", stopwatch.Elapsed);
        }

        try
        {
            foreach (var action in snapshot.Configuration.Pages.SelectMany(x => x.Buttons).SelectMany(x => x.Actions))
            {
                ct.ThrowIfCancellationRequested();

                if (action.Type is "actions" or "command" or "script")
                {
                    throw new InvalidOperationException($"Action type '{action.Type}' is not accepted by the execution API.");
                }

                if (action.Type == "Delay" && int.TryParse(action.Value, out var ms) && ms > 0)
                {
                    await Task.Delay(ms, ct);
                }
                else
                {
                    await portalClient.SendKeyAsync(session.SessionHandle, 100, isPress: true, ct);
                    await portalClient.SendKeyAsync(session.SessionHandle, 100, isPress: false, ct);
                }
            }

            return ExecutionResult.Succeeded(stopwatch.Elapsed);
        }
        catch (OperationCanceledException)
        {
            return ExecutionResult.Failed("EXECUTION_CANCELLED", stopwatch.Elapsed);
        }
        catch (Exception)
        {
            return ExecutionResult.Failed("WAYLAND_EXECUTION_FAILED", stopwatch.Elapsed);
        }
        finally
        {
            await portalClient.CloseSessionAsync(session.SessionHandle, CancellationToken.None);
        }
    }
}
