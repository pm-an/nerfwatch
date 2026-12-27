using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Storage;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Health)]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult> Get([FromServices] ISlackWaterDb db, CancellationToken cancellationToken) =>
        await db.IsReachableAsync(cancellationToken)
            ? Ok()
            : Problem(ErrorTexts.DatabaseUnreachable, statusCode: StatusCodes.Status503ServiceUnavailable);
}
