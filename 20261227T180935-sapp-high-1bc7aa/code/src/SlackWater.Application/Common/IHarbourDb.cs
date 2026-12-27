using Microsoft.EntityFrameworkCore;
using SlackWater.Domain;

namespace SlackWater.Application.Common;

public interface IHarbourDb
{
    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> TidePoints { get; }

    DbSet<HarbourRules> HarbourRules { get; }

    DbSet<HarbourClosure> Closures { get; }

    DbSet<ShipCall> Calls { get; }

    DbSet<CallEvent> CallEvents { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Runs a change in one transaction while no other change to the harbour can run.
    /// A failed result undoes everything.
    /// </summary>
    Task<Result<T>> ChangeAsync<T>(Func<Task<Result<T>>> change, CancellationToken cancellationToken);
}
