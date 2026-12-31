using Microsoft.Extensions.Diagnostics.HealthChecks;
using SlackWater.Infrastructure;

namespace SlackWater.Api.Http;

internal sealed class DatabaseHealthCheck(HarbourDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy();
}
