using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Entities;
using SlackWater.Domain;

namespace SlackWater.Application.Abstractions;

public interface ISlackWaterDb
{
    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> Tides { get; }

    DbSet<HarbourRules> Rules { get; }

    DbSet<ShipCall> Calls { get; }

    DbSet<HarbourClosure> Closures { get; }

    DbSet<CallEvent> CallEvents { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Starts a transaction that runs alone: while it is open, no other one can change the plan of the harbour.
    /// </summary>
    Task<IDbContextTransaction> BeginPlanChangeAsync(CancellationToken cancellationToken);

    Task<bool> IsAvailableAsync(CancellationToken cancellationToken);
}
