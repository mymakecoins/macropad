using System.Text.Json;
using System.Text.Json.Serialization;

namespace MacroPadServer.Utils;

public static class JsonOptions
{
    public static JsonSerializerOptions Default { get; } = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters =
        {
            new JsonStringEnumConverter()
        },
        WriteIndented = false
    };
}

