namespace MacroPad.Application.Security;

public sealed class RateLimitingOptions
{
    public bool Enabled { get; set; } = true;
    public int PairingLimitPerMinute { get; set; } = 5;
    public int GeneralLimitPerMinute { get; set; } = 60;
    public int WindowSeconds { get; set; } = 60;
}
