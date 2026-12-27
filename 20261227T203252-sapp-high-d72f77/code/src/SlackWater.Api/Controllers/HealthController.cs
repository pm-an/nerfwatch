using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Abstractions;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Health)]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult> GetAsync([FromServices] ISlackWaterDb db, CancellationToken cancellationToken) =>
        await db.IsAvailableAsync(cancellationToken) ? Ok() : Problem(statusCode: StatusCodes.Status503ServiceUnavailable);
}
