using Microsoft.EntityFrameworkCore;
using MacroPad.Application.Abstractions;
using MacroPad.Domain.Access;

namespace MacroPad.Infrastructure.Persistence;

public sealed class PairingSessionStore(MacroPadDbContext db) : IPairingSessionStore
{
    public async Task SaveSessionAsync(PairingSession session, CancellationToken ct)
    {
        var entity = new PairingSessionEntity
        {
            Id = session.Id,
            Pin = session.Pin,
            SecretHash = session.SecretHash,
            CertificateFingerprint = session.CertificateFingerprint,
            CreatedAt = session.CreatedAtUtc,
            ExpiresAt = session.ExpiresAtUtc,
            ConsumedAt = session.ConsumedAtUtc
        };

        db.PairingSessions.Add(entity);
        await db.SaveChangesAsync(ct);
    }

    public async Task<PairingSession?> GetActiveSessionAsync(Guid sessionId, CancellationToken ct)
    {
        var entity = await db.PairingSessions.SingleOrDefaultAsync(x => x.Id == sessionId, ct);
        return entity is null ? null : MapToDomain(entity);
    }

    public async Task UpdateSessionAsync(PairingSession session, CancellationToken ct)
    {
        var entity = await db.PairingSessions.SingleOrDefaultAsync(x => x.Id == session.Id, ct);
        if (entity is null)
        {
            return;
        }

        entity.ConsumedAt = session.ConsumedAtUtc;
        await db.SaveChangesAsync(ct);
    }

    private static PairingSession MapToDomain(PairingSessionEntity entity) =>
        PairingSession.Rehydrate(
            entity.Id,
            entity.Pin,
            entity.SecretHash,
            entity.CertificateFingerprint,
            entity.CreatedAt,
            entity.ExpiresAt,
            entity.ConsumedAt);
}
