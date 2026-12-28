using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[Route(Routes.Health)]
public sealed class HealthController : HarbourController
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> Get([FromServices] ISlackWaterDb db, CancellationToken cancellationToken) =>
        await db.AnswersAsync(cancellationToken)
            ? Ok()
            : Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: ProblemTexts.DatabaseDown);
}
