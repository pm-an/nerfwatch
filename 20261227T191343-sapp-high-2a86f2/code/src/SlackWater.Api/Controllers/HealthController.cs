using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Data;

namespace SlackWater.Api.Controllers;

[Route(Routes.Health)]
public sealed class HealthController : HarbourController
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get([FromServices] IHarbourDb db, CancellationToken cancellationToken) =>
        await db.CanConnectAsync(cancellationToken)
            ? Ok()
            : Problem(ApiTexts.DatabaseSilent, statusCode: StatusCodes.Status503ServiceUnavailable);
}
