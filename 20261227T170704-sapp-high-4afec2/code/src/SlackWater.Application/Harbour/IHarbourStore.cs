using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Harbour;

public interface IHarbourStore
{
    DbSet<ShipCall> Calls { get; }

    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> Tides { get; }

    DbSet<HarbourRules> Rules { get; }

    DbSet<HarbourClosure> Closures { get; }

    /// <summary>
    /// Runs one change to the harbour at a time and saves it when it succeeds. The change sees everything that earlier changes saved,
    /// so two of them never take the same berth or channel time.
    /// </summary>
    Task<Result<T>> ChangeAsync<T>(Func<CancellationToken, Task<Result<T>>> change, CancellationToken cancellationToken)
        where T : class;
}
