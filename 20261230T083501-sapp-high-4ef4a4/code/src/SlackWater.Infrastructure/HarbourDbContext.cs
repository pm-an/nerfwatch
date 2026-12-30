using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

internal sealed class HarbourDbContext(DbContextOptions<HarbourDbContext> options) : DbContext(options), IHarbourDb
{
    private const int PlanLock = 1;

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> Tides => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public DbSet<HarbourClosure> Closures => Set<HarbourClosure>();

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<CallEvent> CallEvents => Set<CallEvent>();

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var messages = ChangeTracker.Entries<CallEvent>()
            .Where(entry => entry.State == EntityState.Added)
            .Select(entry => entry.Entity)
            .Select(added => new OutboxMessage(added.At, added.Kind.ToString(), JsonSerializer.Serialize(added, JsonSerializerOptions.Web)))
            .ToList();
        AddRange(messages);
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public async Task<Result<T>> ChangePlansAsync<T>(
        Func<CancellationToken, Task<Result<T>>> change,
        CancellationToken cancellationToken)
        where T : notnull
    {
        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({PlanLock})", cancellationToken);
        var result = await change(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) => Database.CanConnectAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HarbourDbContext).Assembly);
        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(type => type.GetProperties()))
        {
            property.SetColumnName(JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Name));
        }
    }
}
