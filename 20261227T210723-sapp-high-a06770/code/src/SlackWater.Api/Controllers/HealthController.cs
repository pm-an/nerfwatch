using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Data;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Health)]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult> Get([FromServices] IHarbourDb db, CancellationToken cancellationToken) =>
        await db.CanConnectAsync(cancellationToken) ? Ok() : Problem(statusCode: StatusCodes.Status503ServiceUnavailable);
}
