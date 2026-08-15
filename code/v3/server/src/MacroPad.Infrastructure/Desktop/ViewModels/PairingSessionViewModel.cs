using MacroPad.Application.Access;
using MacroPad.Infrastructure.Desktop.QrCode;

namespace MacroPad.Infrastructure.Desktop.ViewModels;

public sealed class PairingSessionViewModel(CreatePairingSessionHandler handler)
{
    public bool HasActiveSession { get; private set; }
    public string Pin { get; private set; } = string.Empty;
    public string RawSecret { get; private set; } = string.Empty;
    public string CertificateFingerprint { get; private set; } = string.Empty;
    public int RemainingSeconds { get; private set; }
    public string QrCodePayload { get; private set; } = string.Empty;
    public bool[,]? QrCodeMatrix { get; private set; }

    public async Task StartSessionAsync(string serverBaseUrl = "http://127.0.0.1:5000", CancellationToken ct = default)
    {
        var result = await handler.HandleAsync("SHA256:MACROPAD_LOCAL_CERT_FINGERPRINT", ct);

        HasActiveSession = true;
        Pin = result.Pin;
        RawSecret = result.RawSecret;
        CertificateFingerprint = result.CertificateFingerprint;
        RemainingSeconds = (int)Math.Max(0, (result.ExpiresAtUtc - DateTimeOffset.UtcNow).TotalSeconds);

        QrCodePayload = $"{serverBaseUrl}|{Pin}|{RawSecret}|{CertificateFingerprint}";
        QrCodeMatrix = QrCodeMatrixGenerator.GenerateMatrix(QrCodePayload);
    }

    public void TickSecond()
    {
        if (RemainingSeconds > 0)
        {
            RemainingSeconds--;
            if (RemainingSeconds == 0)
            {
                HasActiveSession = false;
            }
        }
    }
}
