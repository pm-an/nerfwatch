using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Health;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(ApiRoutes.Health)]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> Get(IHandler<CheckHealthQuery, HealthResponse> handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new CheckHealthQuery(), cancellationToken);
        return result.ToEmptyAnswer();
    }
}
