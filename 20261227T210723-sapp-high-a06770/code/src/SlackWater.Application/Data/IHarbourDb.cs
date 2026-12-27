using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Data;

public interface IHarbourDb
{
    DbSet<Berth> Berths { get; }

    DbSet<TidePoint> Tides { get; }

    DbSet<HarbourRules> Rules { get; }

    DbSet<ClosureEntry> Closures { get; }

    DbSet<ShipCall> Calls { get; }

    DbSet<CallEvent> Events { get; }

    DbSet<OutboxMessage> Outbox { get; }

    /// <summary>A transaction that no other one of this kind runs beside: nobody else moves a stay meanwhile.</summary>
    Task<IDbContextTransaction> BeginExclusiveAsync(CancellationToken cancellationToken);

    Task<bool> CanConnectAsync(CancellationToken cancellationToken);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
