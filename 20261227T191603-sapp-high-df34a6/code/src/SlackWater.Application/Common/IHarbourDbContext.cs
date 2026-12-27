using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Common;

public interface IHarbourDbContext
{
    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> Tides { get; }

    DbSet<HarbourRules> Rules { get; }

    DbSet<RecordedClosure> Closures { get; }

    DbSet<ShipCall> Calls { get; }

    DbSet<CallEvent> CallEvents { get; }

    /// <summary>
    /// Starts a transaction and waits until no other change to the plan of the harbour is running, so that what is
    /// checked is still true when it is saved.
    /// </summary>
    Task<IDbContextTransaction> BeginPlanChangeAsync(CancellationToken cancellationToken);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
