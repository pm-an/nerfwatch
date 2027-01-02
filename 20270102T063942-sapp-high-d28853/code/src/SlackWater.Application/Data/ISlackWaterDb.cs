using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Data;

public interface ISlackWaterDb
{
    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> Tides { get; }

    DbSet<HarbourRules> Rules { get; }

    DbSet<ClosureEntry> Closures { get; }

    DbSet<ShipCall> Calls { get; }

    DbSet<CallEvent> Events { get; }

    DbSet<OutboxMessage> Outbox { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Starts a transaction that holds the harbour: until it ends, no other change to plans or closures
    /// can run, so what is read inside it stays true until it is saved.
    /// </summary>
    Task<IDbContextTransaction> BeginChangeAsync(CancellationToken cancellationToken);

    Task<bool> CanConnectAsync(CancellationToken cancellationToken);
}
