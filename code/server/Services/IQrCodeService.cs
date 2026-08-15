namespace MacroPadServer.Services;

/// <summary>
/// Interface para serviço de geração de QR Codes de pareamento
/// </summary>
public interface IQrCodeService
{
    /// <summary>
    /// Gera um QR Code de pareamento como array de bytes (PNG)
    /// </summary>
    /// <param name="size">Tamanho do QR Code em pixels (padrão: 512)</param>
    /// <returns>Array de bytes representando a imagem PNG do QR Code</returns>
    Task<byte[]> GeneratePairingQrCodeAsync(int size = 512);

    /// <summary>
    /// Obtém os dados JSON que serão codificados no QR Code
    /// </summary>
    /// <returns>String JSON com dados de pareamento</returns>
    Task<string> GetPairingQrCodeDataAsync();

    /// <summary>
    /// Evento disparado quando o QR Code é atualizado (novo PIN gerado)
    /// </summary>
    event EventHandler<QrCodeUpdatedEventArgs>? QrCodeUpdated;

    /// <summary>
    /// Força a regeneração do QR Code (gera novo PIN)
    /// </summary>
    Task RegenerateQrCodeAsync();
}

public class QrCodeUpdatedEventArgs : EventArgs
{
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string Pin { get; set; } = string.Empty;
}






