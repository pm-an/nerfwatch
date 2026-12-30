using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;
using SlackWater.Application.Health;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Health)]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> Get(
        [FromServices] IHandler<CheckHealthQuery, HealthyResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new CheckHealthQuery(), cancellationToken);
        return result.Succeeded ? Ok() : this.ToProblem(result.Failure);
    }
}
