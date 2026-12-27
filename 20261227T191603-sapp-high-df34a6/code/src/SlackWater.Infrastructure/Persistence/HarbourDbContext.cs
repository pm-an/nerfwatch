using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Persistence;

public sealed class HarbourDbContext(DbContextOptions<HarbourDbContext> options) : DbContext(options), IHarbourDbContext
{
    private const long PlanChangeLock = 0x534C41434B;

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> Tides => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public DbSet<RecordedClosure> Closures => Set<RecordedClosure>();

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<CallEvent> CallEvents => Set<CallEvent>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public async Task<IDbContextTransaction> BeginPlanChangeAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({PlanChangeLock})", cancellationToken);
        return transaction;
    }

    /// <summary>Adds one outbox message for every new event, so both are saved together with the change itself.</summary>
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var events = ChangeTracker.Entries<CallEvent>().Where(entry => entry.State == EntityState.Added).Select(entry => entry.Entity);
        OutboxMessages.AddRange(events.Select(ToMessage).ToList());
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HarbourDbContext).Assembly);

    private static OutboxMessage ToMessage(CallEvent change) => new()
    {
        OccurredAt = change.At,
        Type = change.Kind.ToString(),
        Payload = JsonSerializer.Serialize(
            new CallChanged(change.Call.PublicId, change.Call.Revision, change.Details),
            JsonSerializerOptions.Web),
    };

    private sealed record CallChanged(Guid CallId, int Revision, string Details);
}
