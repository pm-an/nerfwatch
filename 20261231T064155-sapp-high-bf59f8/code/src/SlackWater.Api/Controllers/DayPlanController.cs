using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Application.DayPlans;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.DayPlan)]
public sealed class DayPlanController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DayPlanResponse>> Propose(
        [FromServices] GetDayPlanHandler handler, CancellationToken cancellationToken) =>
        this.ToActionResult(await handler.HandleAsync(new GetDayPlanQuery(), cancellationToken));

    [HttpPut]
    public async Task<ActionResult<SaveDayPlanResponse>> Save(
        SaveDayPlanCommand command, [FromServices] SaveDayPlanHandler handler, CancellationToken cancellationToken) =>
        this.ToActionResult(await handler.HandleAsync(command, cancellationToken));
}
