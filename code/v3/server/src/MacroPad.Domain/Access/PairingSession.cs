namespace MacroPad.Domain.Access;

public sealed class PairingSession
{
    public const int DefaultValiditySeconds = 120;

    private PairingSession(
        Guid id,
        string pin,
        string secretHash,
        string certificateFingerprint,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc,
        DateTimeOffset? consumedAtUtc = null)
    {
        Id = id;
        Pin = pin;
        SecretHash = secretHash;
        CertificateFingerprint = certificateFingerprint;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
        ConsumedAtUtc = consumedAtUtc;
    }

    public Guid Id { get; }
    public string Pin { get; }
    public string SecretHash { get; }
    public string CertificateFingerprint { get; }
    public DateTimeOffset CreatedAtUtc { get; }
    public DateTimeOffset ExpiresAtUtc { get; }
    public DateTimeOffset? ConsumedAtUtc { get; private set; }

    public bool IsConsumed => ConsumedAtUtc.HasValue;

    public bool IsExpired(DateTimeOffset nowUtc) => nowUtc >= ExpiresAtUtc;

    public static PairingSession Create(
        Guid id,
        string pin,
        string secretHash,
        string certificateFingerprint,
        DateTimeOffset nowUtc,
        int validitySeconds = DefaultValiditySeconds)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pin);
        ArgumentException.ThrowIfNullOrWhiteSpace(secretHash);
        ArgumentException.ThrowIfNullOrWhiteSpace(certificateFingerprint);

        return new PairingSession(
            id,
            pin,
            secretHash,
            certificateFingerprint,
            nowUtc,
            nowUtc.AddSeconds(validitySeconds));
    }

    public static PairingSession Rehydrate(
        Guid id,
        string pin,
        string secretHash,
        string certificateFingerprint,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc,
        DateTimeOffset? consumedAtUtc)
    {
        return new PairingSession(
            id,
            pin,
            secretHash,
            certificateFingerprint,
            createdAtUtc,
            expiresAtUtc,
            consumedAtUtc);
    }

    public bool TryConsume(DateTimeOffset nowUtc, string providedSecretHash)
    {
        if (IsConsumed || IsExpired(nowUtc) || SecretHash != providedSecretHash)
        {
            return false;
        }

        ConsumedAtUtc = nowUtc;
        return true;
    }
}
