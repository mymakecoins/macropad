using System.Text.Json.Serialization;

namespace MacroPadServer.Models;

public class PageConfig
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("rows")]
    public uint Rows { get; set; }

    [JsonPropertyName("columns")]
    public uint Columns { get; set; }

    [JsonPropertyName("buttons")]
    public List<ButtonConfig> Buttons { get; set; } = new();
}






