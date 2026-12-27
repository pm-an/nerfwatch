using SlackWater.Application.Abstractions;

namespace SlackWater.Application.Health;

internal sealed class CheckHealthHandler(IHarbourDb db) : IHandler<CheckHealthQuery, HealthResponse>
{
    public async Task<Result<HealthResponse>> HandleAsync(CheckHealthQuery request, CancellationToken cancellationToken) =>
        await db.CanConnectAsync(cancellationToken) ? new HealthResponse() : new Failure.Unavailable();
}
