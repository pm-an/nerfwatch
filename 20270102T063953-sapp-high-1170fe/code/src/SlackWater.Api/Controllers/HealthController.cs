using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;
using SlackWater.Application.Health;

namespace SlackWater.Api.Controllers;

[Route(Routes.Health)]
public sealed class HealthController : HarbourController
{
    [HttpGet]
    public async Task<ActionResult> Check(
        [FromServices] IHandler<CheckHealthQuery, HealthyResponse> handler, CancellationToken cancellationToken)
    {
        var outcome = await handler.HandleAsync(new CheckHealthQuery(), cancellationToken);
        return outcome.IsSuccess ? Ok() : ProblemFor(outcome.Failure);
    }
}
