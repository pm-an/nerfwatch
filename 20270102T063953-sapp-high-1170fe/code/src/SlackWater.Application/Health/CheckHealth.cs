using SlackWater.Application.Common;

namespace SlackWater.Application.Health;

public sealed record CheckHealthQuery;

public sealed record HealthyResponse;

internal sealed class CheckHealthHandler(IHarbourStore store) : IHandler<CheckHealthQuery, HealthyResponse>
{
    public async Task<Outcome<HealthyResponse>> HandleAsync(CheckHealthQuery request, CancellationToken cancellationToken) =>
        await store.CanAnswerAsync(cancellationToken) ? new HealthyResponse() : new Failure.Unavailable();
}
