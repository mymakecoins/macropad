using System.Text.Json.Serialization;

namespace MacroPadServer.Models;

public class Action
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("action_type")]
    public ActionType ActionType { get; set; }

    [JsonPropertyName("parameters")]
    public Dictionary<string, object> Parameters { get; set; } = new();
}






