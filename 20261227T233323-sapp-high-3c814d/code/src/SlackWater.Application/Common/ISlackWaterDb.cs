using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Common;

public interface ISlackWaterDb
{
    DbSet<ShipCall> Calls { get; }

    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> Tides { get; }

    DbSet<HarbourRules> Rules { get; }

    DbSet<ClosureRecord> Closures { get; }

    DbSet<CallEvent> Events { get; }

    DbSet<OutboxMessage> Outbox { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Starts a transaction that holds the harbour until it ends. Writers that check the plan run one at a time,
    /// so two requests for the same berth or channel time cannot both pass the check.
    /// </summary>
    Task<IDbContextTransaction> BeginWriteAsync(CancellationToken cancellationToken);
}
