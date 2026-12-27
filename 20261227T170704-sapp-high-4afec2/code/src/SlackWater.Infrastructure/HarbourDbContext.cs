using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

public sealed class HarbourDbContext(DbContextOptions<HarbourDbContext> options) : DbContext(options), IHarbourStore
{
    /// <summary>Names the advisory lock that every change to the harbour takes.</summary>
    private const long HarbourLock = 0x534C41434B;

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> Tides => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public DbSet<HarbourClosure> Closures => Set<HarbourClosure>();

    public async Task<Result<T>> ChangeAsync<T>(Func<CancellationToken, Task<Result<T>>> change, CancellationToken cancellationToken)
        where T : class
    {
        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({HarbourLock})", cancellationToken);
        var result = await change(cancellationToken);
        if (result.Succeeded)
        {
            await SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return result;
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        AddOutboxMessages();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HarbourDbContext).Assembly);
        modelBuilder.UseSnakeCaseColumns();
    }

    /// <summary>One message for every event, in the transaction that stores the event.</summary>
    private void AddOutboxMessages()
    {
        var messages = ChangeTracker.Entries<ShipCall>()
            .SelectMany(call => call.Entity.Events
                .Where(entry => Entry(entry).State == EntityState.Added)
                .Select(entry => MessageFor(call.Entity, entry)))
            .ToList();
        Set<OutboxMessage>().AddRange(messages);
    }

    private static OutboxMessage MessageFor(ShipCall call, CallEvent entry)
    {
        var kind = entry.Kind.ToString();
        var payload = JsonSerializer.Serialize(
            new { callId = call.PublicId, revision = call.Revision, kind, at = entry.At, details = entry.Details });
        return new OutboxMessage { At = entry.At, Kind = kind, Payload = payload };
    }
}
