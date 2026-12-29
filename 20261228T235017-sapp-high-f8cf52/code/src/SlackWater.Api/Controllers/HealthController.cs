using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Health;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Health)]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult> Get(
        [FromServices] CheckHealthHandler handler, CancellationToken cancellationToken) =>
        await handler.HandleAsync(cancellationToken)
            ? Ok()
            : Problem(statusCode: StatusCodes.Status503ServiceUnavailable);
}
