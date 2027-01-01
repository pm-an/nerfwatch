using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Data;

public interface IHarbourDb
{
    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> TidePoints { get; }

    DbSet<HarbourRules> Rules { get; }

    DbSet<AnnouncedClosure> Closures { get; }

    DbSet<ShipCall> Calls { get; }

    /// <summary>
    /// Starts a transaction that waits for every other one started here, so that what it reads about the harbour
    /// still holds when it saves.
    /// </summary>
    Task<IDbContextTransaction> BeginExclusiveAsync(CancellationToken cancellationToken);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    Task<bool> AnswersAsync(CancellationToken cancellationToken);
}
