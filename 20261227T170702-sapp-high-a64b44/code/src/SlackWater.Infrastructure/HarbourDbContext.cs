using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Storage;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Infrastructure;

internal sealed class HarbourDbContext(DbContextOptions<HarbourDbContext> options, TimeProvider time) : DbContext(options), IHarbourDb
{
    /// <summary>Any number will do, as long as every change of the plan locks the same one.</summary>
    private const long PlanLock = 5_147_001;

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> Tides => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public DbSet<StoredClosure> Closures => Set<StoredClosure>();

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<CallEvent> CallEvents => Set<CallEvent>();

    public async Task<IDbContextTransaction> BeginPlanChangeAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({PlanLock})", cancellationToken);
        return transaction;
    }

    public Task<bool> AnswersAsync(CancellationToken cancellationToken) => Database.CanConnectAsync(cancellationToken);

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        RecordCallChanges();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HarbourDbContext).Assembly);
        modelBuilder.UseSnakeCaseColumns();
    }

    private void RecordCallChanges()
    {
        var now = time.GetUtcNow();
        foreach (var call in ChangeTracker.Entries<ShipCall>().Select(entry => entry.Entity).ToArray())
        {
            foreach (var change in call.TakeChanges())
            {
                CallEvents.Add(new CallEvent { Call = call, At = now, Kind = change.Kind, Details = change.Details });
                Set<OutboxMessage>().Add(new OutboxMessage
                {
                    MessageId = Guid.NewGuid(),
                    At = now,
                    Type = $"call.{change.Kind}",
                    Payload = JsonSerializer.Serialize(new { CallId = call.PublicId, call.Revision, change.Details }, JsonSerializerOptions.Web),
                });
            }
        }
    }
}
