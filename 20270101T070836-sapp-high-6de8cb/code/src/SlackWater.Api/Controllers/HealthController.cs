using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Data;

namespace SlackWater.Api.Controllers;

[Route(Routes.Health)]
public sealed class HealthController : HarbourController
{
    [HttpGet]
    public async Task<IActionResult> Get([FromServices] IHarbourDb db, CancellationToken cancellationToken) =>
        await db.IsAvailableAsync(cancellationToken)
            ? Ok()
            : Problem(statusCode: StatusCodes.Status503ServiceUnavailable);
}
