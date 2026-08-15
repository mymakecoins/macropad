using System.Text.Json.Serialization;

namespace MacroPadServer.Models;

public class ButtonConfig
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("label")]
    public string Label { get; set; } = string.Empty;

    [JsonPropertyName("icon_path")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? IconPath { get; set; }

    [JsonPropertyName("icon_name")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? IconName { get; set; }

    [JsonPropertyName("actions")]
    public List<Action> Actions { get; set; } = new();

    [JsonPropertyName("target_page_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TargetPageId { get; set; }
}






