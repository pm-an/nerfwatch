using SlackWater.Application.Persistence;

namespace SlackWater.Application.Health;

public sealed class CheckHealthHandler(IHarbourDbContext db)
{
    public Task<bool> HandleAsync(CancellationToken cancellationToken) => db.IsAvailableAsync(cancellationToken);
}
