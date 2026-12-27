using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.DayPlans;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.DayPlan)]
public sealed class DayPlanController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult> Get(
        [FromServices] GetDayPlanHandler handler, CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(new(), cancellationToken));

    [HttpPut]
    public async Task<ActionResult> Save(
        SaveDayPlanCommand command, [FromServices] SaveDayPlanHandler handler, CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(command, cancellationToken));
}
