using SlackWater.Application.Data;

namespace SlackWater.Application.Health;

public sealed class CheckHealthHandler(IHarbourStore store)
{
    public Task<bool> HandleAsync(CancellationToken cancellationToken) => store.IsReachableAsync(cancellationToken);
}
