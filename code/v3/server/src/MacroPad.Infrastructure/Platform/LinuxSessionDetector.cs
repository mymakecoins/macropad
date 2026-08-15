namespace MacroPad.Infrastructure.Platform;

public enum LinuxSessionType
{
    Unknown,
    X11,
    Wayland
}

public interface ILinuxSessionDetector
{
    LinuxSessionType DetectSessionType();
}

public sealed class LinuxSessionDetector(IDictionary<string, string?>? environmentVariables = null) : ILinuxSessionDetector
{
    public LinuxSessionType DetectSessionType()
    {
        string? GetVar(string name) =>
            environmentVariables is not null
                ? (environmentVariables.TryGetValue(name, out var val) ? val : null)
                : Environment.GetEnvironmentVariable(name);

        var sessionType = GetVar("XDG_SESSION_TYPE")?.Trim().ToLowerInvariant();
        if (sessionType == "wayland")
        {
            return LinuxSessionType.Wayland;
        }

        if (sessionType == "x11")
        {
            return LinuxSessionType.X11;
        }

        var waylandDisplay = GetVar("WAYLAND_DISPLAY");
        if (!string.IsNullOrWhiteSpace(waylandDisplay))
        {
            return LinuxSessionType.Wayland;
        }

        var display = GetVar("DISPLAY");
        if (!string.IsNullOrWhiteSpace(display))
        {
            return LinuxSessionType.X11;
        }

        return LinuxSessionType.Unknown;
    }
}
