namespace MacroPad.Infrastructure.Platform;

public interface IAutostartService
{
    bool IsAutostartEnabled();
    Task SetAutostartEnabledAsync(bool enabled);
}
