using Microsoft.EntityFrameworkCore;
using SlackWater.Domain;

namespace SlackWater.Application.Storage;

public interface ISlackWaterDb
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
    /// Runs a change in one transaction while no other change to the harbour plan runs,
    /// so what it reads stays true until it is saved.
    /// </summary>
    Task<T> ChangeHarbourAsync<T>(Func<CancellationToken, Task<T>> change, CancellationToken cancellationToken);

    Task<bool> IsReachableAsync(CancellationToken cancellationToken);
}
