using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[Route(Routes.Health)]
public sealed class HealthController(IHarbourDb db) : ApiController
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> GetAsync(CancellationToken cancellationToken) =>
        await db.CanConnectAsync(cancellationToken)
            ? Ok()
            : Problem(ProblemTexts.NoDatabase, statusCode: StatusCodes.Status503ServiceUnavailable);
}
