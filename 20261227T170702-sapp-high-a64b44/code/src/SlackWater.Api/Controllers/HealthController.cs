using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;

namespace SlackWater.Api.Controllers;

[Route(Routes.Health)]
public sealed class HealthController(IHarbourDb db) : HarbourController
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckAsync(CancellationToken cancellationToken) =>
        await db.AnswersAsync(cancellationToken)
            ? Ok()
            : Problem(ErrorTexts.DatabaseSilent, statusCode: StatusCodes.Status503ServiceUnavailable);
}
