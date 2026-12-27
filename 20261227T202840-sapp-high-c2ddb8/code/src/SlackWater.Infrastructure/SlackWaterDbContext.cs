using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Storage;
using SlackWater.Domain;
using SlackWater.Infrastructure.Mapping;

namespace SlackWater.Infrastructure;

public sealed class SlackWaterDbContext(DbContextOptions<SlackWaterDbContext> options) : DbContext(options), ISlackWaterDb
{
    /// <summary>Names the one lock that every change to the harbour plan waits for.</summary>
    private const long HarbourLock = 20270101;

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> TidePoints => Set<TidePoint>();

    public DbSet<HarbourRules> HarbourRules => Set<HarbourRules>();

    public DbSet<HarbourClosure> Closures => Set<HarbourClosure>();

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<CallEvent> CallEvents => Set<CallEvent>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public async Task<T> ChangeHarbourAsync<T>(Func<CancellationToken, Task<T>> change, CancellationToken cancellationToken)
    {
        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({HarbourLock})", cancellationToken);
        var result = await change(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public Task<bool> IsReachableAsync(CancellationToken cancellationToken) => Database.CanConnectAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SlackWaterDbContext).Assembly);
        modelBuilder.UseSnakeCaseColumns();
    }
}
