using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Entities;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

internal sealed class SlackWaterDbContext(DbContextOptions<SlackWaterDbContext> options) : DbContext(options), ISlackWaterDb
{
    // Any number will do, as long as every change of the plan uses the same one.
    private const string LockPlan = "SELECT pg_advisory_xact_lock(5180)";

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> Tides => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<HarbourClosure> Closures => Set<HarbourClosure>();

    public DbSet<CallEvent> CallEvents => Set<CallEvent>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public async Task<IDbContextTransaction> BeginPlanChangeAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlRawAsync(LockPlan, cancellationToken);
        return transaction;
    }

    public Task<bool> IsAvailableAsync(CancellationToken cancellationToken) => Database.CanConnectAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SlackWaterDbContext).Assembly);
}
