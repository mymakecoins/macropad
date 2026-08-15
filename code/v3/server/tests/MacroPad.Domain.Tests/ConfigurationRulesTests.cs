using MacroPad.Domain.Configuration;

namespace MacroPad.Domain.Tests;

public sealed class ConfigurationRulesTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(32)]
    public void Validate_accepts_page_counts_at_the_global_limits(int pageCount)
    {
        var configuration = CreateConfiguration(pageCount, buttonsPerPage: 1, actionsPerButton: 0);

        var result = ConfigurationRules.Validate(configuration);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(33)]
    public void Validate_reports_a_deterministic_error_for_page_counts_outside_the_global_limits(int pageCount)
    {
        var configuration = CreateConfiguration(pageCount, buttonsPerPage: 1, actionsPerButton: 0);

        var error = Assert.Single(ConfigurationRules.Validate(configuration).Errors);

        Assert.Equal("PAGE_COUNT_OUT_OF_RANGE", error.Code);
        Assert.Equal("Page count must be between 1 and 32.", error.Message);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(32)]
    public void Validate_accepts_button_counts_at_the_global_limits(int buttonsPerPage)
    {
        var configuration = CreateConfiguration(pageCount: 1, buttonsPerPage, actionsPerButton: 0);

        var result = ConfigurationRules.Validate(configuration);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(33)]
    public void Validate_reports_a_deterministic_error_for_button_counts_outside_the_global_limits(int buttonsPerPage)
    {
        var configuration = CreateConfiguration(pageCount: 1, buttonsPerPage, actionsPerButton: 0);

        var error = Assert.Single(ConfigurationRules.Validate(configuration).Errors);

        Assert.Equal("BUTTON_COUNT_OUT_OF_RANGE", error.Code);
        Assert.Equal("Button count must be between 1 and 32.", error.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public void Validate_accepts_action_counts_at_the_global_limits(int actionsPerButton)
    {
        var configuration = CreateConfiguration(pageCount: 1, buttonsPerPage: 1, actionsPerButton);

        var result = ConfigurationRules.Validate(configuration);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_reports_a_deterministic_error_for_more_than_eight_actions_on_a_button()
    {
        var configuration = CreateConfiguration(pageCount: 1, buttonsPerPage: 1, actionsPerButton: 9);

        var error = Assert.Single(ConfigurationRules.Validate(configuration).Errors);

        Assert.Equal("ACTION_COUNT_OUT_OF_RANGE", error.Code);
        Assert.Equal("Action count must be between 0 and 8.", error.Message);
    }

    [Theory]
    [InlineData(MacroActionTypes.KeyboardShortcut)]
    [InlineData(MacroActionTypes.Text)]
    [InlineData(MacroActionTypes.SystemCommand)]
    [InlineData(MacroActionTypes.Delay)]
    [InlineData(MacroActionTypes.NavigateToPage)]
    public void Validate_accepts_each_action_type_defined_by_the_domain(string type)
    {
        var configuration = CreateConfiguration(pageCount: 1, buttonsPerPage: 1, actionsPerButton: 1, actionType: type);

        var result = ConfigurationRules.Validate(configuration);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_rejects_an_unknown_action_type_with_a_deterministic_error()
    {
        var configuration = CreateConfiguration(pageCount: 1, buttonsPerPage: 1, actionsPerButton: 1, actionType: "unsupported");

        var error = Assert.Single(ConfigurationRules.Validate(configuration).Errors);

        Assert.Equal("UNKNOWN_ACTION_TYPE", error.Code);
        Assert.Equal("Action type 'unsupported' is not supported.", error.Message);
    }

    private static MacroPadConfiguration CreateConfiguration(
        int pageCount,
        int buttonsPerPage,
        int actionsPerButton,
        string actionType = MacroActionTypes.KeyboardShortcut)
    {
        var actions = Enumerable.Range(0, actionsPerButton)
            .Select(_ => new MacroAction(actionType))
            .ToArray();
        var buttons = Enumerable.Range(0, buttonsPerPage)
            .Select(_ => new MacroButton(actions))
            .ToArray();
        var pages = Enumerable.Range(0, pageCount)
            .Select(_ => new MacroPage(buttons))
            .ToArray();

        return new MacroPadConfiguration(pages);
    }
}
