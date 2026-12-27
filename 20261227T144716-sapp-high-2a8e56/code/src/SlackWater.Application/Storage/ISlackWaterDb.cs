using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Storage;

public interface ISlackWaterDb
{
    DbSet<ShipCall> Calls { get; }

    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> Tides { get; }

    DbSet<HarbourRules> Rules { get; }

    DbSet<HarbourClosure> Closures { get; }

    DbSet<CallEvent> CallEvents { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }

    /// <summary>
    /// Starts a transaction that waits for every other change to planned calls. Two plans that each fit
    /// on their own can break the rules together, and a revision per call does not notice that.
    /// </summary>
    Task<IDbContextTransaction> BeginPlanChangeAsync(CancellationToken cancellationToken);

    Task<bool> IsReachableAsync(CancellationToken cancellationToken);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
