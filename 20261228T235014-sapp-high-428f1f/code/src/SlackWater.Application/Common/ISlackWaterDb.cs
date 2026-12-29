using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Common;

public interface ISlackWaterDb
{
    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> TidePoints { get; }

    DbSet<HarbourRules> Rules { get; }

    DbSet<HarbourClosure> Closures { get; }

    DbSet<ShipCall> Calls { get; }

    /// <summary>
    /// Starts a transaction that waits for every other one started here. What it reads stays true until it commits,
    /// so two requests can never take the same berth or channel time.
    /// </summary>
    Task<IDbContextTransaction> BeginHarbourChangeAsync(CancellationToken cancellationToken);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    Task<bool> AnswersAsync(CancellationToken cancellationToken);
}
