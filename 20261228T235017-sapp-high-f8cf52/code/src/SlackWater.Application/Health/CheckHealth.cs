using SlackWater.Application.Data;

namespace SlackWater.Application.Health;

public sealed class CheckHealthHandler(IHarbourDb db)
{
    public Task<bool> HandleAsync(CancellationToken cancellationToken) => db.IsReachableAsync(cancellationToken);
}
