using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Common;

public interface ISlackWaterDb
{
    DbSet<ShipCall> Calls { get; }

    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> TidePoints { get; }

    DbSet<HarbourClosure> Closures { get; }

    DbSet<HarbourRules> Rules { get; }

    /// <summary>
    /// Starts a transaction and waits until no other one changes the harbour.
    /// What is read after this stays true until the transaction ends, so two requests never both get the same water.
    /// </summary>
    Task<IDbContextTransaction> BeginHarbourChangeAsync(CancellationToken cancellationToken);

    /// <summary>Saves all changes in one transaction, with one outbox message for each new call event.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    Task<bool> AnswersAsync(CancellationToken cancellationToken);
}
