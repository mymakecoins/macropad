using MacroPad.Application.Execution;
using MacroPad.Domain.Configuration;
using MacroPad.Infrastructure.Platform.X11;

namespace MacroPad.IntegrationTests;

public sealed class X11InputExecutorTests
{
    [Fact]
    public void ModifierTracker_releases_all_held_keys_on_dispose()
    {
        var releasedKeys = new List<uint>();
        using (var tracker = new ModifierTracker(key => releasedKeys.Add(key)))
        {
            tracker.RecordPress(10); // Ctrl
            tracker.RecordPress(20); // Alt
            tracker.RecordRelease(10); // Ctrl released manually
            tracker.RecordPress(30); // Shift
        }

        // On Dispose, only 20 and 30 should be released
        Assert.Equal(new uint[] { 20, 30 }, releasedKeys);
    }

    [Fact]
    public async Task X11InputExecutor_executes_shortcut_and_releases_modifiers_in_finally()
    {
        var mockDriver = new MockX11Driver();
        var executor = new X11InputExecutor(mockDriver);

        var actions = new List<MacroAction>
        {
            new("KeyboardShortcut", "Ctrl+Alt+T"),
            new("Delay", "50")
        };

        var config = new MacroPadConfiguration(new[]
        {
            new MacroPage(new[]
            {
                new MacroButton(actions)
            })
        });

        var snapshot = new MacroSnapshot(Guid.NewGuid(), config);
        var context = new MacroPad.Application.Execution.ExecutionContext(Guid.NewGuid(), Guid.NewGuid(), snapshot.Id);

        var result = await executor.ExecuteAsync(snapshot, context, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Contains(mockDriver.Events, e => e.IsPress && e.KeysymName.Equals("ctrl", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(mockDriver.Events, e => e.IsPress && e.KeysymName.Equals("alt", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(mockDriver.Events, e => e.IsPress && e.KeysymName.Equals("t", StringComparison.OrdinalIgnoreCase));

        // Verify all pressed keys were released
        Assert.True(mockDriver.AreAllKeysReleased());
    }

    [Fact]
    public async Task X11InputExecutor_releases_modifiers_even_when_driver_throws_exception()
    {
        var mockDriver = new MockX11Driver { ThrowOnKey = "t" };
        var executor = new X11InputExecutor(mockDriver);

        var actions = new List<MacroAction>
        {
            new("KeyboardShortcut", "Ctrl+T")
        };

        var config = new MacroPadConfiguration(new[]
        {
            new MacroPage(new[]
            {
                new MacroButton(actions)
            })
        });

        var snapshot = new MacroSnapshot(Guid.NewGuid(), config);
        var context = new MacroPad.Application.Execution.ExecutionContext(Guid.NewGuid(), Guid.NewGuid(), snapshot.Id);

        var result = await executor.ExecuteAsync(snapshot, context, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("X11_EXECUTION_FAILED", result.ErrorCode);

        // Even though "t" threw an exception, Ctrl must have been released by finally block
        Assert.True(mockDriver.AreAllKeysReleased());
    }
}
