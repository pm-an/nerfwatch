using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.DayPlans;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.DayPlan)]
public sealed class DayPlanController : ControllerBase
{
    [HttpGet]
    public async Task<DayPlanResponse> ProposeAsync(
        [FromServices] ProposeDayPlanHandler handler,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(new ProposeDayPlanQuery(), cancellationToken);

    [HttpPut]
    public async Task<ActionResult> SaveAsync(
        SaveDayPlanCommand command,
        [FromServices] SaveDayPlanHandler handler,
        CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(command, cancellationToken));
}
