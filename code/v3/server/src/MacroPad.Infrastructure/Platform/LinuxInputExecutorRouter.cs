using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;
using MacroPad.Infrastructure.Execution;
using MacroPad.Infrastructure.Platform.Wayland;
using MacroPad.Infrastructure.Platform.X11;
using Microsoft.Extensions.DependencyInjection;

namespace MacroPad.Infrastructure.Platform;

public sealed class LinuxInputExecutorRouter(
    ILinuxSessionDetector sessionDetector,
    IServiceProvider serviceProvider) : IInputExecutor
{
    public Task<ExecutionResult> ExecuteAsync(MacroSnapshot snapshot, MacroPad.Application.Execution.ExecutionContext context, CancellationToken ct)
    {
        var sessionType = sessionDetector.DetectSessionType();

        IInputExecutor executor = sessionType switch
        {
            LinuxSessionType.Wayland => serviceProvider.GetRequiredService<WaylandInputExecutor>(),
            LinuxSessionType.X11 => serviceProvider.GetRequiredService<X11InputExecutor>(),
            _ => serviceProvider.GetRequiredService<FakeInputExecutor>()
        };

        return executor.ExecuteAsync(snapshot, context, ct);
    }
}
