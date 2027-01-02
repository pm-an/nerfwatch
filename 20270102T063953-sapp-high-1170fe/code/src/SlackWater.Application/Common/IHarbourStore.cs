using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Common;

public interface IHarbourStore
{
    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> TidePoints { get; }

    DbSet<HarbourRules> Rules { get; }

    DbSet<HarbourClosure> Closures { get; }

    DbSet<ShipCall> Calls { get; }

    DbSet<CallEvent> CallEvents { get; }

    /// <summary>
    /// Starts a transaction in which no one else can change the plan. Whether a plan is valid depends on rows that
    /// other requests add, which a revision on a single call cannot guard. Undone unless it is committed.
    /// </summary>
    Task<IDbContextTransaction> BeginExclusiveAsync(CancellationToken cancellationToken);

    /// <summary>Saves the changes, and with every new call event one outbox message.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    Task<bool> CanAnswerAsync(CancellationToken cancellationToken);
}
