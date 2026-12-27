using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

public sealed class SlackWaterDbContext(DbContextOptions<SlackWaterDbContext> options) : DbContext(options), ISlackWaterDb
{
    private const long PlanLock = 1;

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> Tides => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public DbSet<HarbourClosure> Closures => Set<HarbourClosure>();

    public DbSet<CallEvent> CallEvents => Set<CallEvent>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public async Task<IDbContextTransaction> BeginPlanChangeAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({PlanLock})", cancellationToken);
        return transaction;
    }

    public Task<bool> IsReachableAsync(CancellationToken cancellationToken) => Database.CanConnectAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SlackWaterDbContext).Assembly);
}
