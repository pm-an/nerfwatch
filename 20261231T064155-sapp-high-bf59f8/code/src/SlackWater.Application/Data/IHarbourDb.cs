using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Data;

public interface IHarbourDb
{
    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> Tides { get; }

    DbSet<HarbourRules> Rules { get; }

    DbSet<ClosureEntry> Closures { get; }

    DbSet<ShipCall> Calls { get; }

    DbSet<CallEvent> CallEvents { get; }

    DbSet<OutboxMessage> Outbox { get; }

    /// <summary>
    /// Begins a transaction that holds the harbour to itself until it ends, so that what a change
    /// has checked still holds when it is saved.
    /// </summary>
    Task<IDbContextTransaction> BeginHarbourChangeAsync(CancellationToken cancellationToken);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
