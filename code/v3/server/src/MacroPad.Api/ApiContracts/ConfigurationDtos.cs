using System.Text.Json;
using System.Text.Json.Serialization;
using MacroPad.Domain.Configuration;

namespace MacroPad.Api.ApiContracts;

public sealed record ConfigurationDto(IReadOnlyList<PageDto> Pages, long? Version = null)
{
    public Guid? Id { get; init; }
}
public sealed record PageDto(IReadOnlyList<ButtonDto> Buttons);
public sealed record ButtonDto(IReadOnlyList<ActionDto> Actions);
public sealed record ActionDto(string Type, JsonElement? Payload = null);

public static class ConfigurationDtoMapper
{
    public static MacroPadConfiguration ToDomain(ConfigurationDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        return new MacroPadConfiguration(dto.Pages.Select(page => new MacroPage(
            page.Buttons.Select(button => new MacroButton(
                button.Actions.Select(action => new MacroAction(action.Type)))))));
    }

    public static ConfigurationDto FromRecord(MacroPad.Application.Configuration.ConfigurationRecord record) =>
        new(record.Configuration.Pages.Select(page => new PageDto(
            page.Buttons.Select(button => new ButtonDto(
                button.Actions.Select(action => new ActionDto(action.Type)).ToArray())).ToArray())).ToArray(), record.Version)
        { Id = record.Id };
}
