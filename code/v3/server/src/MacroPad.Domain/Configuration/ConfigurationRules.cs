namespace MacroPad.Domain.Configuration;

public static class ConfigurationRules
{
    private static readonly HashSet<string> KnownActionTypes =
    [
        MacroActionTypes.KeyboardShortcut,
        MacroActionTypes.Text,
        MacroActionTypes.SystemCommand,
        MacroActionTypes.Delay,
        MacroActionTypes.NavigateToPage
    ];

    public static ConfigurationValidationResult Validate(MacroPadConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var errors = new List<ConfigurationValidationError>();

        if (configuration.Pages.Count is < ConfigurationLimits.MinimumPages or > ConfigurationLimits.MaximumPages)
        {
            errors.Add(new ConfigurationValidationError(
                "PAGE_COUNT_OUT_OF_RANGE",
                "Page count must be between 1 and 32."));
        }

        foreach (var page in configuration.Pages)
        {
            if (page.Buttons.Count is < ConfigurationLimits.MinimumButtonsPerPage or > ConfigurationLimits.MaximumButtonsPerPage)
            {
                errors.Add(new ConfigurationValidationError(
                    "BUTTON_COUNT_OUT_OF_RANGE",
                    "Button count must be between 1 and 32."));
            }

            foreach (var button in page.Buttons)
            {
                if (button.Actions.Count is < ConfigurationLimits.MinimumActionsPerButton or > ConfigurationLimits.MaximumActionsPerButton)
                {
                    errors.Add(new ConfigurationValidationError(
                        "ACTION_COUNT_OUT_OF_RANGE",
                        "Action count must be between 0 and 8."));
                }

                foreach (var action in button.Actions)
                {
                    if (!KnownActionTypes.Contains(action.Type))
                    {
                        errors.Add(new ConfigurationValidationError(
                            "UNKNOWN_ACTION_TYPE",
                            $"Action type '{action.Type}' is not supported."));
                    }
                }
            }
        }

        return errors.Count == 0
            ? ConfigurationValidationResult.Valid()
            : ConfigurationValidationResult.Invalid(errors);
    }
}
