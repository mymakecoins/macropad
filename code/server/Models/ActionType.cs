using System.Text.Json.Serialization;

namespace MacroPadServer.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ActionType
{
    KeyboardShortcut,
    Text,
    SystemCommand,
    Delay,
    NavigateToPage
}






