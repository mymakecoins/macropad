using MacroPad.Infrastructure.Platform;

namespace MacroPad.Infrastructure.Desktop.ViewModels;

public sealed class AutostartViewModel
{
    private readonly IAutostartService _autostartService;

    public AutostartViewModel(IAutostartService autostartService)
    {
        _autostartService = autostartService;
        IsEnabled = _autostartService.IsAutostartEnabled();
    }

    public bool IsEnabled { get; private set; }

    public async Task ToggleAutostartAsync()
    {
        var nextState = !IsEnabled;
        await _autostartService.SetAutostartEnabledAsync(nextState);
        IsEnabled = _autostartService.IsAutostartEnabled();
    }
}
