namespace MacroPad.Domain.Configuration;

public static class ConfigurationLimits
{
    public const int MinimumPages = 1;
    public const int MaximumPages = 32;
    public const int MinimumButtonsPerPage = 1;
    public const int MaximumButtonsPerPage = 32;
    public const int MinimumActionsPerButton = 0;
    public const int MaximumActionsPerButton = 8;
}

public static class MacroActionTypes
{
    public const string KeyboardShortcut = "keyboardShortcut";
    public const string Text = "text";
    public const string SystemCommand = "systemCommand";
    public const string Delay = "delay";
    public const string NavigateToPage = "navigateToPage";
}

public sealed class MacroPadConfiguration
{
    public MacroPadConfiguration(IEnumerable<MacroPage> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);
        Pages = Array.AsReadOnly(pages.ToArray());
    }

    public IReadOnlyList<MacroPage> Pages { get; }
}

public sealed class MacroPage
{
    public MacroPage(IEnumerable<MacroButton> buttons)
    {
        ArgumentNullException.ThrowIfNull(buttons);
        Buttons = Array.AsReadOnly(buttons.ToArray());
    }

    public IReadOnlyList<MacroButton> Buttons { get; }
}

public sealed class MacroButton
{
    public MacroButton(IEnumerable<MacroAction> actions)
    {
        ArgumentNullException.ThrowIfNull(actions);
        Actions = Array.AsReadOnly(actions.ToArray());
    }

    public IReadOnlyList<MacroAction> Actions { get; }
}

public sealed record MacroAction(string Type, string? Value = null);

public sealed record ConfigurationValidationError(string Code, string Message);

public sealed class ConfigurationValidationResult
{
    private ConfigurationValidationResult(IEnumerable<ConfigurationValidationError> errors)
    {
        Errors = Array.AsReadOnly(errors.ToArray());
    }

    public IReadOnlyList<ConfigurationValidationError> Errors { get; }

    public bool IsValid => Errors.Count == 0;

    public static ConfigurationValidationResult Valid() => new([]);

    public static ConfigurationValidationResult Invalid(IEnumerable<ConfigurationValidationError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        return new ConfigurationValidationResult(errors);
    }
}
