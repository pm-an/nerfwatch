using SlackWater.Application.Common;
using SlackWater.Application.Storage;

namespace SlackWater.Application.Health;

public sealed record CheckHealthQuery;

public sealed record HealthyResponse;

internal sealed class CheckHealthHandler(IHarbourDb db) : IHandler<CheckHealthQuery, HealthyResponse>
{
    public async Task<Result<HealthyResponse>> HandleAsync(CheckHealthQuery request, CancellationToken cancellationToken) =>
        await db.CanConnectAsync(cancellationToken)
            ? new HealthyResponse()
            : new Failure.Unavailable(ErrorTexts.DatabaseSilent);
}
