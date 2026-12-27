using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.DayPlans;

namespace SlackWater.Api.Controllers;

[Route(Routes.DayPlan)]
public sealed class DayPlanController : HarbourController
{
    [HttpGet]
    public async Task<IActionResult> Propose(
        [FromServices] ProposeDayPlanHandler handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new ProposeDayPlanQuery(), cancellationToken));

    [HttpPut]
    public async Task<IActionResult> Save(
        SaveDayPlanCommand command, [FromServices] SaveDayPlanHandler handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(command, cancellationToken));
}
