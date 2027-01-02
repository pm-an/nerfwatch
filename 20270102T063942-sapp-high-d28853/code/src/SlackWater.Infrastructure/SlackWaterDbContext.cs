using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

public sealed class SlackWaterDbContext(DbContextOptions<SlackWaterDbContext> options) : DbContext(options), ISlackWaterDb
{
    // Any number will do, as long as every writer of this harbour takes the same one.
    private const long HarbourLock = 5_109_204_227;

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> Tides => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public DbSet<ClosureEntry> Closures => Set<ClosureEntry>();

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<CallEvent> Events => Set<CallEvent>();

    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    public async Task<IDbContextTransaction> BeginChangeAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({HarbourLock})", cancellationToken);
        return transaction;
    }

    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) => Database.CanConnectAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SlackWaterDbContext).Assembly);
    }
}
