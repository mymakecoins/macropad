using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MacroPad.Application.Configuration;
using MacroPad.Application.Abstractions;
using MacroPad.Domain.Configuration;

namespace MacroPad.Infrastructure.Persistence;

public sealed class ConfigurationRepository(MacroPadDbContext db) : IConfigurationRepository
{
    public async Task<ConfigurationRecord> CreateAsync(MacroPadConfiguration configuration, CancellationToken ct)
    {
        Validate(configuration);
        var entity = ToEntity(Guid.NewGuid(), configuration, 1);
        db.Configurations.Add(entity);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            throw;
        }
        return ToRecord(entity);
    }

    public async Task<IReadOnlyList<ConfigurationRecord>> ListAsync(CancellationToken ct) =>
        (await db.Configurations.AsNoTracking().Include(x => x.Pages).ThenInclude(x => x.Buttons).ThenInclude(x => x.Actions).ToListAsync(ct))
        .Select(ToRecord).ToArray();

    public async Task<ConfigurationRecord?> FindByIdAsync(Guid configurationId, CancellationToken ct)
    {
        var entity = await Query().AsNoTracking().SingleOrDefaultAsync(x => x.Id == configurationId, ct);
        return entity is null ? null : ToRecord(entity);
    }

    public async Task UpdateAsync(ConfigurationRecord record, CancellationToken ct)
    {
        Validate(record.Configuration);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var updated = await db.Configurations
            .Where(x => x.Id == record.Id && x.Version == record.Version - 1)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Version, record.Version)
                .SetProperty(x => x.PageCount, record.Configuration.Pages.Count)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (updated != 1) throw new DbUpdateConcurrencyException();

        await db.Actions.Where(x => x.Button.Page.ConfigurationId == record.Id).ExecuteDeleteAsync(ct);
        await db.Buttons.Where(x => x.Page.ConfigurationId == record.Id).ExecuteDeleteAsync(ct);
        await db.Pages.Where(x => x.ConfigurationId == record.Id).ExecuteDeleteAsync(ct);
        var replacement = ToEntity(record.Id, record.Configuration, record.Version);
        db.Pages.AddRange(replacement.Pages);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<bool> DeleteAsync(Guid configurationId, CancellationToken ct)
    {
        if (await db.Executions.AnyAsync(x => x.MacroId == configurationId, ct)) return false;
        var entity = await db.Configurations.SingleOrDefaultAsync(x => x.Id == configurationId, ct);
        if (entity is null) return false;
        db.Configurations.Remove(entity);
        await db.SaveChangesAsync(ct);
        return true;
    }

    private IQueryable<ConfigurationEntity> Query() => db.Configurations.Include(x => x.Pages).ThenInclude(x => x.Buttons).ThenInclude(x => x.Actions);

    private static void Validate(MacroPadConfiguration configuration)
    {
        if (!ConfigurationRules.Validate(configuration).IsValid) throw new DbUpdateException("Configuration violates domain constraints.");
    }

    private static ConfigurationEntity ToEntity(Guid id, MacroPadConfiguration configuration, long version)
    {
        var entity = new ConfigurationEntity { Id = id, Version = version, PageCount = configuration.Pages.Count, UpdatedAt = DateTimeOffset.UtcNow };
        ReplaceChildren(entity, configuration);
        return entity;
    }

    private static void ReplaceChildren(ConfigurationEntity entity, MacroPadConfiguration configuration)
    {
        entity.Pages = configuration.Pages.Select((page, pageIndex) => new PageEntity
        {
            Id = Guid.NewGuid(), ConfigurationId = entity.Id, Position = pageIndex + 1,
            Buttons = page.Buttons.Select((button, buttonIndex) => new ButtonEntity
            {
                Id = Guid.NewGuid(), Position = buttonIndex + 1,
                Actions = button.Actions.Select((action, actionIndex) => new ActionEntity
                {
                    Id = Guid.NewGuid(), Position = actionIndex + 1, Type = action.Type
                }).ToList()
            }).ToList()
        }).ToList();
    }

    private static ConfigurationRecord ToRecord(ConfigurationEntity entity) =>
        new(entity.Id, new MacroPadConfiguration(entity.Pages.OrderBy(x => x.Position).Select(page => new MacroPage(
            page.Buttons.OrderBy(x => x.Position).Select(button => new MacroButton(
                button.Actions.OrderBy(x => x.Position).Select(action => new MacroAction(action.Type))))))), entity.Version);
}
