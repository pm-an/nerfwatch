using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Health;

namespace SlackWater.Api.Controllers;

[Route(Routes.Health)]
public sealed class HealthController : HarbourController
{
    [HttpGet]
    public async Task<ActionResult> Get([FromServices] CheckHealthHandler handler, CancellationToken cancellationToken) =>
        await handler.HandleAsync(cancellationToken) ? Ok() : StatusCode(StatusCodes.Status503ServiceUnavailable);
}
