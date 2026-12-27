using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Outbox;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

public sealed class HarbourDbContext(DbContextOptions<HarbourDbContext> options) : DbContext(options), IHarbourDb
{
    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<CallEvent> CallEvents => Set<CallEvent>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbSet<HarbourClosure> Closures => Set<HarbourClosure>();

    public IQueryable<Berth> Berths => Set<Berth>().AsNoTracking();

    public IQueryable<TidePoint> Tides => Set<TidePoint>().AsNoTracking();

    public IQueryable<HarbourRules> Rules => Set<HarbourRules>().AsNoTracking();

    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) => Database.CanConnectAsync(cancellationToken);

    public async Task<IHarbourTransaction> BeginChangeAsync(CancellationToken cancellationToken) =>
        await HarbourTransaction.BeginAsync(this, cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HarbourDbContext).Assembly);
        modelBuilder.UseSnakeCaseColumns();
    }
}
