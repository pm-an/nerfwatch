using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[Route(Routes.Health)]
public sealed class HealthController(ISlackWaterDb db) : ApiController
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        await db.AnswersAsync(cancellationToken)
            ? Ok()
            : Problem(ApiTexts.DatabaseSilent, statusCode: StatusCodes.Status503ServiceUnavailable);
}
