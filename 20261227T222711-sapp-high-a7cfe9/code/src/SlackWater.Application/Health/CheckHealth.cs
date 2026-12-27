using SlackWater.Application.Abstractions;

namespace SlackWater.Application.Health;

public sealed record CheckHealthQuery;

public sealed class CheckHealthHandler(IHarbourDbContext db)
{
    public Task<bool> HandleAsync(CheckHealthQuery query, CancellationToken cancellationToken) =>
        db.IsReachableAsync(cancellationToken);
}
