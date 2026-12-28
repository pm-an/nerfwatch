using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.DayPlans;

namespace SlackWater.Api.Controllers;

[Route(ApiRoutes.DayPlan)]
public sealed class DayPlanController : HarbourController
{
    [HttpGet]
    public async Task<IActionResult> Get([FromServices] GetDayPlanHandler handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new GetDayPlanQuery(), cancellationToken));

    [HttpPut]
    public async Task<IActionResult> Save(
        SaveDayPlanCommand command, [FromServices] SaveDayPlanHandler handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(command, cancellationToken));
}
