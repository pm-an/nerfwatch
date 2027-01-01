using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Data;

public interface IHarbourDb
{
    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> Tides { get; }

    DbSet<HarbourRules> Rules { get; }

    DbSet<ClosureEntry> Closures { get; }

    DbSet<ShipCall> Calls { get; }

    DbSet<CallEvent> Events { get; }

    DbSet<OutboxMessage> Outbox { get; }

    /// <summary>
    /// Starts a transaction that waits until no other one is changing the plan, so that what it reads stays true.
    /// </summary>
    Task<IDbContextTransaction> BeginPlanningAsync(CancellationToken cancellationToken);

    Task<bool> IsAvailableAsync(CancellationToken cancellationToken);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
