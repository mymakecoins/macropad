using System.Text.Json.Serialization;

namespace MacroPadServer.Models;

public class Profile
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; set; }

    [JsonPropertyName("pages")]
    public List<PageConfig> Pages { get; set; } = new();

    [JsonPropertyName("current_page_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CurrentPageId { get; set; }
}






