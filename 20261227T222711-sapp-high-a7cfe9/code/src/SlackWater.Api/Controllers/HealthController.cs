using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Health;

namespace SlackWater.Api.Controllers;

[Route(Routes.Health)]
public sealed class HealthController : HarbourController
{
    [HttpGet]
    public async Task<IActionResult> Get([FromServices] CheckHealthHandler handler, CancellationToken cancellationToken) =>
        await handler.HandleAsync(new CheckHealthQuery(), cancellationToken)
            ? Ok()
            : Problem(statusCode: StatusCodes.Status503ServiceUnavailable);
}
