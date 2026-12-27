using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Infrastructure.Persistence;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Health)]
public sealed class HealthController(DatabaseHealth database) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        await database.AnswersAsync(cancellationToken)
            ? Ok()
            : Problem(HttpTexts.DatabaseSilent, statusCode: StatusCodes.Status503ServiceUnavailable);
}
