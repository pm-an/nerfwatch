using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Data;

public interface IHarbourDb
{
    DbSet<ShipCall> Calls { get; }

    DbSet<CallEvent> CallEvents { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }

    DbSet<HarbourClosure> Closures { get; }

    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> Tides { get; }

    DbSet<HarbourRules> Rules { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Starts a transaction that no other change to the harbour can overlap, so that two requests
    /// for the same berth or channel time cannot both pass the rules.
    /// </summary>
    Task<IDbContextTransaction> BeginHarbourChangeAsync(CancellationToken cancellationToken);

    Task<bool> IsReachableAsync(CancellationToken cancellationToken);
}
