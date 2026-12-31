using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Health)]
public sealed class HealthController(IHarbourDb db) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        await db.AnswersAsync(cancellationToken)
            ? Ok()
            : Problem(title: ProblemTitles.DatabaseDown, statusCode: StatusCodes.Status503ServiceUnavailable);
}
