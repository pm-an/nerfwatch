using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

public sealed class HarbourDbContext(DbContextOptions<HarbourDbContext> options) : DbContext(options), IHarbourDb
{
    /// <summary>The key of the advisory lock that all changes to the plan share.</summary>
    private const long HarbourLock = 0x536C61636B;

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> Tides => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public DbSet<ClosureEntry> Closures => Set<ClosureEntry>();

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<CallEvent> CallEvents => Set<CallEvent>();

    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    public async Task<IDbContextTransaction> BeginHarbourChangeAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({HarbourLock})", cancellationToken);
        return transaction;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HarbourDbContext).Assembly);
    }
}
