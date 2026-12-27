using Microsoft.AspNetCore.Mvc;
using SlackWater.Infrastructure;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Health)]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get([FromServices] HarbourDatabase database, CancellationToken cancellationToken) =>
        await database.AnswersAsync(cancellationToken) ? Ok() : StatusCode(StatusCodes.Status503ServiceUnavailable);
}
