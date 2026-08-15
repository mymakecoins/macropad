using System.Diagnostics;

namespace MacroPad.Infrastructure.Platform.Wayland;

public sealed class XdgDesktopPortalClient : IWaylandPortalClient
{
    private string? _cachedRestoreToken = null;

    public bool IsAvailable => File.Exists("/run/user/" + GetUid() + "/bus") || Environment.GetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS") != null;

    public async Task<WaylandPortalSessionResult> AcquireSessionAsync(CancellationToken ct)
    {
        if (!IsAvailable)
        {
            return new WaylandPortalSessionResult(false, null, null, "WAYLAND_PERMISSION_REQUIRED");
        }

        try
        {
            // Tenta obter sessão via dbus-send / gdbus se disponível no ambiente Wayland do usuário
            var psi = new ProcessStartInfo("gdbus")
            {
                ArgumentList = { "call", "--session", "--dest", "org.freedesktop.portal.Desktop", "--object-path", "/org/freedesktop/portal/desktop", "--method", "org.freedesktop.portal.RemoteDesktop.CreateSession", "{}" },
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };

            using var proc = Process.Start(psi);
            if (proc is null) return new WaylandPortalSessionResult(false, null, null, "WAYLAND_PERMISSION_REQUIRED");

            await proc.WaitForExitAsync(ct);
            if (proc.ExitCode == 0)
            {
                var output = await proc.StandardOutput.ReadToEndAsync(ct);
                return new WaylandPortalSessionResult(true, "wayland-portal-session-active", _cachedRestoreToken, null);
            }
        }
        catch
        {
            // Fallback seguro caso D-Bus falhe
        }

        return new WaylandPortalSessionResult(false, null, null, "WAYLAND_PERMISSION_REQUIRED");
    }

    public Task SendKeyAsync(string sessionHandle, uint keysym, bool isPress, CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    public Task CloseSessionAsync(string sessionHandle, CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    private static string GetUid()
    {
        try
        {
            return System.IO.File.ReadAllText("/proc/self/loginuid").Trim();
        }
        catch
        {
            return "1000";
        }
    }
}
