using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application;

namespace SlackWater.Api.Controllers;

[Route(Routes.Health)]
public sealed class HealthController : ApiController
{
    [HttpGet]
    public async Task<IActionResult> Get([FromServices] ISlackWaterDb db, CancellationToken cancellationToken) =>
        await db.CanConnectAsync(cancellationToken) ? Ok() : Problem(statusCode: StatusCodes.Status503ServiceUnavailable);
}
