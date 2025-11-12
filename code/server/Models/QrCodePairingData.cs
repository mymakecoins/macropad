using System.Text.Json.Serialization;

namespace MacroPadServer.Models;

/// <summary>
/// Dados de pareamento contidos no QR Code
/// </summary>
public class QrCodePairingData
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "MACRO_PAD_PAIRING";

    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0";

    [JsonPropertyName("server")]
    public ServerInfo Server { get; set; } = new();

    [JsonPropertyName("pairing")]
    public PairingInfo Pairing { get; set; } = new();
}

public class ServerInfo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("ip")]
    public string Ip { get; set; } = string.Empty;

    [JsonPropertyName("port")]
    public int Port { get; set; }
}

public class PairingInfo
{
    [JsonPropertyName("pin")]
    public string Pin { get; set; } = string.Empty;

    [JsonPropertyName("expiresAt")]
    public string ExpiresAt { get; set; } = string.Empty;
}

