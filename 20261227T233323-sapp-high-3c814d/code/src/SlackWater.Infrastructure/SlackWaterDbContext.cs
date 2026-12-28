using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

public sealed class SlackWaterDbContext(DbContextOptions<SlackWaterDbContext> options) : DbContext(options), ISlackWaterDb
{
    /// <summary>Any fixed number: the key of the advisory lock all writers share.</summary>
    private const long HarbourLock = 5147;

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> Tides => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public DbSet<ClosureRecord> Closures => Set<ClosureRecord>();

    public DbSet<CallEvent> Events => Set<CallEvent>();

    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    public async Task<IDbContextTransaction> BeginWriteAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({HarbourLock})", cancellationToken);
        return transaction;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SlackWaterDbContext).Assembly);
}
