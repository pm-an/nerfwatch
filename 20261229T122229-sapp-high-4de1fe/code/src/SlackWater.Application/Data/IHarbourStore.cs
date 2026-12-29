using Microsoft.EntityFrameworkCore;

namespace SlackWater.Application.Data;

public interface IHarbourStore
{
    DbSet<BerthEntity> Berths { get; }

    DbSet<CallEntity> Calls { get; }

    DbSet<TidePointEntity> Tides { get; }

    DbSet<ClosureEntity> Closures { get; }

    DbSet<RulesEntity> Rules { get; }

    DbSet<CallEventEntity> Events { get; }

    DbSet<OutboxMessageEntity> Outbox { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>Starts a transaction that no other holder of one runs beside, so checks stay true until commit.</summary>
    Task<IHarbourTransaction> BeginExclusiveAsync(CancellationToken cancellationToken);

    Task<bool> IsReachableAsync(CancellationToken cancellationToken);
}

public interface IHarbourTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);
}
