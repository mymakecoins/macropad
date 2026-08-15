using MacroPad.Infrastructure.Platform;

namespace MacroPad.Infrastructure.Desktop.ViewModels;

public sealed class ServerStatusViewModel
{
    public ServerStatusViewModel(ILinuxSessionDetector sessionDetector, string serverUrl = "http://127.0.0.1:5000")
    {
        ServerUrl = serverUrl;
        SessionType = sessionDetector.DetectSessionType();
        IsRunning = true;
    }

    public bool IsRunning { get; }
    public string ServerUrl { get; }
    public LinuxSessionType SessionType { get; }
}
