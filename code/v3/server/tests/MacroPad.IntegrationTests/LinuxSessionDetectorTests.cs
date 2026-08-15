using MacroPad.Infrastructure.Platform;

namespace MacroPad.IntegrationTests;

public sealed class LinuxSessionDetectorTests
{
    [Theory]
    [InlineData("wayland", null, null, LinuxSessionType.Wayland)]
    [InlineData("Wayland", null, null, LinuxSessionType.Wayland)]
    [InlineData("x11", null, null, LinuxSessionType.X11)]
    [InlineData("X11", null, null, LinuxSessionType.X11)]
    [InlineData(null, "wayland-0", null, LinuxSessionType.Wayland)]
    [InlineData(null, null, ":0", LinuxSessionType.X11)]
    [InlineData(null, null, null, LinuxSessionType.Unknown)]
    public void Detect_identifies_correct_session_type(
        string? xdgSessionType,
        string? waylandDisplay,
        string? display,
        LinuxSessionType expected)
    {
        var env = new Dictionary<string, string?>();
        if (xdgSessionType is not null) env["XDG_SESSION_TYPE"] = xdgSessionType;
        if (waylandDisplay is not null) env["WAYLAND_DISPLAY"] = waylandDisplay;
        if (display is not null) env["DISPLAY"] = display;

        var detector = new LinuxSessionDetector(env);
        var sessionType = detector.DetectSessionType();

        Assert.Equal(expected, sessionType);
    }
}
