using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Data;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Health)]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get([FromServices] ISlackWaterDb db, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        return await db.CanConnectAsync(cancellationToken) ? Ok() : Problem(statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}
