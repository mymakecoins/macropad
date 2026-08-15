namespace MacroPad.Domain.Access;

public sealed class AuthorizedDevice
{
    private AuthorizedDevice(
        Guid id,
        string name,
        Guid installationId,
        string tokenHash,
        DateTimeOffset createdAtUtc,
        DateTimeOffset? lastSeenAtUtc = null,
        DateTimeOffset? revokedAtUtc = null)
    {
        Id = id;
        Name = name;
        InstallationId = installationId;
        TokenHash = tokenHash;
        CreatedAtUtc = createdAtUtc;
        LastSeenAtUtc = lastSeenAtUtc;
        RevokedAtUtc = revokedAtUtc;
    }

    public Guid Id { get; }
    public string Name { get; private set; }
    public Guid InstallationId { get; }
    public string TokenHash { get; }
    public DateTimeOffset CreatedAtUtc { get; }
    public DateTimeOffset? LastSeenAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public bool IsRevoked => RevokedAtUtc.HasValue;

    public static AuthorizedDevice Create(
        Guid id,
        string name,
        Guid installationId,
        string tokenHash,
        DateTimeOffset nowUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);

        return new AuthorizedDevice(
            id,
            name.Trim(),
            installationId,
            tokenHash,
            nowUtc);
    }

    public static AuthorizedDevice Rehydrate(
        Guid id,
        string name,
        Guid installationId,
        string tokenHash,
        DateTimeOffset createdAtUtc,
        DateTimeOffset? lastSeenAtUtc,
        DateTimeOffset? revokedAtUtc)
    {
        return new AuthorizedDevice(
            id,
            name,
            installationId,
            tokenHash,
            createdAtUtc,
            lastSeenAtUtc,
            revokedAtUtc);
    }

    public void Revoke(DateTimeOffset nowUtc)
    {
        if (!IsRevoked)
        {
            RevokedAtUtc = nowUtc;
        }
    }

    public void RecordActivity(DateTimeOffset nowUtc)
    {
        LastSeenAtUtc = nowUtc;
    }

    public void Rename(string newName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newName);
        Name = newName.Trim();
    }
}
