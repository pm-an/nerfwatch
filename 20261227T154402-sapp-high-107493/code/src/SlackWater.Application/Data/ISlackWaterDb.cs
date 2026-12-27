using Microsoft.EntityFrameworkCore;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Data;

public interface ISlackWaterDb
{
    DbSet<ShipCall> Calls { get; }

    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> Tides { get; }

    DbSet<HarbourRules> Rules { get; }

    DbSet<HarbourClosure> Closures { get; }

    DbSet<CallEvent> Events { get; }

    DbSet<OutboxMessage> Outbox { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    Task<bool> CanConnectAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Runs the work in a transaction that no other exclusive work overlaps,
    /// so that two changes can never both take the same berth or channel time.
    /// </summary>
    Task<T> RunExclusivelyAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken);
}
