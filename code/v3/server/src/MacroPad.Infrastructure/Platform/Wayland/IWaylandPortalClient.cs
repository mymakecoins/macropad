namespace MacroPad.Infrastructure.Platform.Wayland;

public sealed record WaylandPortalSessionResult(bool Success, string? SessionHandle, string? RestoreToken, string? ErrorCode);

public interface IWaylandPortalClient
{
    bool IsAvailable { get; }
    Task<WaylandPortalSessionResult> AcquireSessionAsync(CancellationToken ct);
    Task SendKeyAsync(string sessionHandle, uint keysym, bool isPress, CancellationToken ct);
    Task CloseSessionAsync(string sessionHandle, CancellationToken ct);
}

public sealed class MockWaylandPortalClient : IWaylandPortalClient
{
    public bool IsPermissionGranted { get; set; } = true;
    public bool WasSessionCreated { get; private set; }
    public bool WasSessionClosed { get; private set; }
    public bool IsAvailable => true;

    public Task<WaylandPortalSessionResult> AcquireSessionAsync(CancellationToken ct)
    {
        if (!IsPermissionGranted)
        {
            return Task.FromResult(new WaylandPortalSessionResult(false, null, null, "WAYLAND_PERMISSION_REQUIRED"));
        }

        WasSessionCreated = true;
        return Task.FromResult(new WaylandPortalSessionResult(true, "mock-session-handle-123", "mock-restore-token-abc", null));
    }

    public Task SendKeyAsync(string sessionHandle, uint keysym, bool isPress, CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    public Task CloseSessionAsync(string sessionHandle, CancellationToken ct)
    {
        WasSessionClosed = true;
        return Task.CompletedTask;
    }
}
