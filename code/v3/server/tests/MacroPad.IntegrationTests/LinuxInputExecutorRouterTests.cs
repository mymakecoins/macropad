using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;
using MacroPad.Domain.Configuration;
using MacroPad.Infrastructure.Execution;
using MacroPad.Infrastructure.Platform;
using MacroPad.Infrastructure.Platform.Wayland;
using MacroPad.Infrastructure.Platform.X11;
using Microsoft.Extensions.DependencyInjection;

namespace MacroPad.IntegrationTests;

public sealed class LinuxInputExecutorRouterTests
{
    [Fact]
    public async Task Router_delegates_to_WaylandInputExecutor_when_session_is_Wayland()
    {
        var mockPortal = new MockWaylandPortalClient();
        var services = new ServiceCollection();
        services.AddSingleton<WaylandInputExecutor>(new WaylandInputExecutor(mockPortal));
        services.AddSingleton<X11InputExecutor>(new X11InputExecutor(new MockX11Driver()));
        services.AddSingleton<FakeInputExecutor>(new FakeInputExecutor(new FakeExecutionSink()));
        var sp = services.BuildServiceProvider();

        var detector = new LinuxSessionDetector(new Dictionary<string, string?> { ["XDG_SESSION_TYPE"] = "wayland" });
        var router = new LinuxInputExecutorRouter(detector, sp);

        var snapshot = CreateSnapshot();
        var context = CreateContext(snapshot.Id);

        var result = await router.ExecuteAsync(snapshot, context, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(mockPortal.WasSessionCreated);
    }

    [Fact]
    public async Task Router_delegates_to_X11InputExecutor_when_session_is_X11()
    {
        var mockX11 = new MockX11Driver();
        var services = new ServiceCollection();
        services.AddSingleton<WaylandInputExecutor>(new WaylandInputExecutor(new MockWaylandPortalClient()));
        services.AddSingleton<X11InputExecutor>(new X11InputExecutor(mockX11));
        services.AddSingleton<FakeInputExecutor>(new FakeInputExecutor(new FakeExecutionSink()));
        var sp = services.BuildServiceProvider();

        var detector = new LinuxSessionDetector(new Dictionary<string, string?> { ["XDG_SESSION_TYPE"] = "x11" });
        var router = new LinuxInputExecutorRouter(detector, sp);

        var snapshot = CreateSnapshot();
        var context = CreateContext(snapshot.Id);

        var result = await router.ExecuteAsync(snapshot, context, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Contains(mockX11.Events, e => e.IsPress);
    }

    [Fact]
    public async Task Router_delegates_to_FakeInputExecutor_when_session_is_Unknown()
    {
        var sink = new FakeExecutionSink();
        var services = new ServiceCollection();
        services.AddSingleton<WaylandInputExecutor>(new WaylandInputExecutor(new MockWaylandPortalClient()));
        services.AddSingleton<X11InputExecutor>(new X11InputExecutor(new MockX11Driver()));
        services.AddSingleton<FakeInputExecutor>(new FakeInputExecutor(sink));
        var sp = services.BuildServiceProvider();

        var detector = new LinuxSessionDetector(new Dictionary<string, string?>());
        var router = new LinuxInputExecutorRouter(detector, sp);

        var snapshot = CreateSnapshot();
        var context = CreateContext(snapshot.Id);

        var result = await router.ExecuteAsync(snapshot, context, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotEmpty(sink.Calls);
    }

    private static MacroSnapshot CreateSnapshot() => new(Guid.NewGuid(), new MacroPadConfiguration(new[]
    {
        new MacroPage(new[]
        {
            new MacroButton(new[] { new MacroAction("keyboardShortcut", "Ctrl+T") })
        })
    }));

    private static MacroPad.Application.Execution.ExecutionContext CreateContext(Guid snapshotId) =>
        new(Guid.NewGuid(), Guid.NewGuid(), snapshotId);
}
