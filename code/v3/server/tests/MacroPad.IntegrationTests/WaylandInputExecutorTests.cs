using MacroPad.Application.Execution;
using MacroPad.Domain.Configuration;
using MacroPad.Infrastructure.Platform.Wayland;

namespace MacroPad.IntegrationTests;

public sealed class WaylandInputExecutorTests
{
    [Fact]
    public async Task WaylandInputExecutor_returns_WAYLAND_PERMISSION_REQUIRED_when_portal_permission_is_denied()
    {
        var mockPortal = new MockWaylandPortalClient { IsPermissionGranted = false };
        var executor = new WaylandInputExecutor(mockPortal);

        var snapshot = new MacroSnapshot(Guid.NewGuid(), new MacroPadConfiguration(new[]
        {
            new MacroPage(new[]
            {
                new MacroButton(new[] { new MacroAction("keyboardShortcut", "Ctrl+T") })
            })
        }));

        var context = new MacroPad.Application.Execution.ExecutionContext(Guid.NewGuid(), Guid.NewGuid(), snapshot.Id);

        var result = await executor.ExecuteAsync(snapshot, context, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("WAYLAND_PERMISSION_REQUIRED", result.ErrorCode);
    }

    [Fact]
    public async Task WaylandInputExecutor_executes_successfully_when_portal_permission_is_granted()
    {
        var mockPortal = new MockWaylandPortalClient { IsPermissionGranted = true };
        var executor = new WaylandInputExecutor(mockPortal);

        var snapshot = new MacroSnapshot(Guid.NewGuid(), new MacroPadConfiguration(new[]
        {
            new MacroPage(new[]
            {
                new MacroButton(new[] { new MacroAction("keyboardShortcut", "Ctrl+T") })
            })
        }));

        var context = new MacroPad.Application.Execution.ExecutionContext(Guid.NewGuid(), Guid.NewGuid(), snapshot.Id);

        var result = await executor.ExecuteAsync(snapshot, context, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(mockPortal.WasSessionCreated);
        Assert.True(mockPortal.WasSessionClosed);
    }
}
