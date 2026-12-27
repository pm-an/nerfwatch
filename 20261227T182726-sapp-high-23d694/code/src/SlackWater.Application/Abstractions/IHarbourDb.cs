using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Outbox;
using SlackWater.Domain;

namespace SlackWater.Application.Abstractions;

public interface IHarbourDb
{
    DbSet<ShipCall> Calls { get; }

    DbSet<CallEvent> CallEvents { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }

    DbSet<HarbourClosure> Closures { get; }

    IQueryable<Berth> Berths { get; }

    IQueryable<TidePoint> Tides { get; }

    IQueryable<HarbourRules> Rules { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    Task<bool> CanConnectAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Starts a transaction that is the only one to change the harbour until it ends, so that a plan is checked against the
    /// same harbour it is saved in. Without a commit nothing is saved.
    /// </summary>
    Task<IHarbourTransaction> BeginChangeAsync(CancellationToken cancellationToken);
}
