using System.Text.Json.Serialization;

namespace MacroPadServer.Models;

public class Message
{
    [JsonPropertyName("type")]
    public MessageType MessageType { get; set; }

    [JsonPropertyName("data")]
    public Dictionary<string, object> Data { get; set; } = new();

    public Message()
    {
    }

    public Message(MessageType messageType)
    {
        MessageType = messageType;
        Data = new Dictionary<string, object>();
    }

    public Message WithData(string key, object value)
    {
        Data[key] = value;
        return this;
    }
}






