using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Common;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Infrastructure;

public sealed class HarbourDbContext(DbContextOptions<HarbourDbContext> options) : DbContext(options), IHarbourDbContext
{
    /// <summary>The PostgreSQL advisory lock that everything that changes the plan takes.</summary>
    private const long PlanLock = 0x51_ACC;

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<CallEvent> CallEvents => Set<CallEvent>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbSet<HarbourClosure> Closures => Set<HarbourClosure>();

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> TidePoints => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public async Task<T> WithPlanLockAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken)
    {
        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({PlanLock})", cancellationToken);
        var result = await work();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public Task<bool> IsReachableAsync(CancellationToken cancellationToken) => Database.CanConnectAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HarbourDbContext).Assembly);
}
