using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

public sealed class HarbourDbContext(DbContextOptions<HarbourDbContext> options) : DbContext(options), IHarbourDb
{
    // Any number will do: the database holds one harbour.
    private const long HarbourLock = 1;

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<CallEvent> CallEvents => Set<CallEvent>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbSet<HarbourClosure> Closures => Set<HarbourClosure>();

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> Tides => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public async Task<IDbContextTransaction> BeginHarbourChangeAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({HarbourLock})", cancellationToken);
        return transaction;
    }

    public Task<bool> IsReachableAsync(CancellationToken cancellationToken) =>
        Database.CanConnectAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HarbourDbContext).Assembly);
    }
}
