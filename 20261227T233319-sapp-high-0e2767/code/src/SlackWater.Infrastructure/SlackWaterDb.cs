using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

public sealed class SlackWaterDb(DbContextOptions<SlackWaterDb> options) : DbContext(options), ISlackWaterDb
{
    // Any number will do, as long as nothing else in this database locks the same one.
    private const long HarbourLock = 7_225_829;

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> TidePoints => Set<TidePoint>();

    public DbSet<HarbourClosure> Closures => Set<HarbourClosure>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public async Task<IDbContextTransaction> BeginHarbourChangeAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({HarbourLock})", cancellationToken);
        return transaction;
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var changes = ChangeTracker.Entries<CallEvent>().Where(entry => entry.State == EntityState.Added);
        Set<OutboxMessage>().AddRange([.. changes.Select(entry => OutboxMessage.About(entry.Entity))]);
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public Task<bool> AnswersAsync(CancellationToken cancellationToken) => Database.CanConnectAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SlackWaterDb).Assembly);
        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties()))
        {
            property.SetColumnName(JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Name));
        }
    }
}
