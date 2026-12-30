using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Storage;

public interface IHarbourDb
{
    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> Tides { get; }

    DbSet<HarbourRules> Rules { get; }

    DbSet<HarbourClosure> Closures { get; }

    DbSet<ShipCall> Calls { get; }

    DbSet<CallEvent> CallEvents { get; }

    /// <summary>Saves the changes with an outbox message for every new call event, all in one transaction.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Runs a change that depends on the plans of other ships. Only one such change runs at a time,
    /// so what it has checked is still true when it saves.
    /// </summary>
    Task<Result<T>> ChangePlansAsync<T>(Func<CancellationToken, Task<Result<T>>> change, CancellationToken cancellationToken)
        where T : notnull;

    Task<bool> CanConnectAsync(CancellationToken cancellationToken);
}
