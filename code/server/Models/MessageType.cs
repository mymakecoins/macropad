using System.Text.Json.Serialization;

namespace MacroPadServer.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MessageType
{
    [JsonPropertyName("DISCOVERY")]
    Discovery,
    
    [JsonPropertyName("DISCOVERY_RESPONSE")]
    DiscoveryResponse,
    
    [JsonPropertyName("PAIR")]
    Pair,
    
    [JsonPropertyName("PAIR_SUCCESS")]
    PairSuccess,
    
    [JsonPropertyName("PAIR_FAILED")]
    PairFailed,
    
    [JsonPropertyName("EXECUTE")]
    Execute,
    
    [JsonPropertyName("STATUS")]
    Status,
    
    [JsonPropertyName("ERROR")]
    Error
}






