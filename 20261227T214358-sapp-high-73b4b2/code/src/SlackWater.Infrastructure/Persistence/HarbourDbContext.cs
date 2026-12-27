using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Persistence;

namespace SlackWater.Infrastructure.Persistence;

public sealed class HarbourDbContext(DbContextOptions<HarbourDbContext> options) : DbContext(options), IHarbourDbContext
{
    // Any fixed number that nothing else in this database locks on.
    private const long PlanLock = 0x536C61636B;

    public DbSet<BerthEntity> Berths => Set<BerthEntity>();

    public DbSet<TideEntity> Tides => Set<TideEntity>();

    public DbSet<RulesEntity> Rules => Set<RulesEntity>();

    public DbSet<ClosureEntity> Closures => Set<ClosureEntity>();

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<CallEvent> CallEvents => Set<CallEvent>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public async Task<IDbContextTransaction> BeginPlanChangeAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({PlanLock})", cancellationToken);
        return transaction;
    }

    public Task<bool> IsAvailableAsync(CancellationToken cancellationToken) => Database.CanConnectAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HarbourDbContext).Assembly);
}
