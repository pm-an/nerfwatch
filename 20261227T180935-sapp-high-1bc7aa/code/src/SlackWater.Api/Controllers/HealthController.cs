using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Infrastructure;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Health)]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get([FromServices] SlackWaterDbContext db, CancellationToken cancellationToken) =>
        await db.Database.CanConnectAsync(cancellationToken) ? Ok() : StatusCode(StatusCodes.Status503ServiceUnavailable);
}
