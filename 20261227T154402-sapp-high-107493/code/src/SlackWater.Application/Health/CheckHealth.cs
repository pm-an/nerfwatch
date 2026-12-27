using SlackWater.Application.Data;

namespace SlackWater.Application.Health;

public sealed class CheckHealthHandler(ISlackWaterDb db)
{
    public Task<bool> HandleAsync(CancellationToken cancellationToken) => db.CanConnectAsync(cancellationToken);
}
