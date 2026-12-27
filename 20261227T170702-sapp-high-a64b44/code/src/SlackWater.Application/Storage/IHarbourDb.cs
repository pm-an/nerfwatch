using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Storage;

public interface IHarbourDb
{
    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> Tides { get; }

    DbSet<HarbourRules> Rules { get; }

    DbSet<StoredClosure> Closures { get; }

    DbSet<ShipCall> Calls { get; }

    DbSet<CallEvent> CallEvents { get; }

    /// <summary>Saves everything together, with a history event and an outbox message for every change to a call.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Starts a transaction that waits until no other one like it is open. Whoever reads the plan to decide about a change
    /// does it in here, so that two requests never both take the same water.
    /// </summary>
    Task<IDbContextTransaction> BeginPlanChangeAsync(CancellationToken cancellationToken);

    Task<bool> AnswersAsync(CancellationToken cancellationToken);
}
