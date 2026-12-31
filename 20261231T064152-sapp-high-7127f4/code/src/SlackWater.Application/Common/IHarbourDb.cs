using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Common;

public interface IHarbourDb
{
    DbSet<ShipCall> Calls { get; }

    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> TidePoints { get; }

    DbSet<HarbourRules> Rules { get; }

    DbSet<AnnouncedClosure> Closures { get; }

    /// <summary>Starts a transaction that waits for any other change of the harbour to end, so that two plans never compete.</summary>
    Task<IDbContextTransaction> BeginHarbourChangeAsync(CancellationToken cancellationToken);

    Task<bool> AnswersAsync(CancellationToken cancellationToken);

    /// <summary>Saves the changes together with an outbox message for every new call event.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
