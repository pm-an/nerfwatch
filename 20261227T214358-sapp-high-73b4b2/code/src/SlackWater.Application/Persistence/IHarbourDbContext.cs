using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace SlackWater.Application.Persistence;

public interface IHarbourDbContext
{
    DbSet<BerthEntity> Berths { get; }

    DbSet<TideEntity> Tides { get; }

    DbSet<RulesEntity> Rules { get; }

    DbSet<ClosureEntity> Closures { get; }

    DbSet<ShipCall> Calls { get; }

    DbSet<CallEvent> CallEvents { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Starts a transaction that no other change to the plan can overlap, so that what it checks
    /// is still true when it commits.
    /// </summary>
    Task<IDbContextTransaction> BeginPlanChangeAsync(CancellationToken cancellationToken);

    Task<bool> IsAvailableAsync(CancellationToken cancellationToken);
}
